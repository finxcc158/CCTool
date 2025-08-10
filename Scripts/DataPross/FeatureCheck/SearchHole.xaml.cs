using ArcGIS.Core.Data;
using ArcGIS.Core.Data.UtilityNetwork.Trace;
using ArcGIS.Core.Geometry;
using ArcGIS.Desktop.Core;
using ArcGIS.Desktop.Framework.Threading.Tasks;
using ArcGIS.Desktop.Mapping;
using CCTool.Scripts.Manager;
using CCTool.Scripts.ToolManagers;
using CCTool.Scripts.ToolManagers.Extensions;
using CCTool.Scripts.ToolManagers.Managers;
using NPOI.OpenXmlFormats.Vml;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using System.Windows.Shapes;
using Polygon = ArcGIS.Core.Geometry.Polygon;


namespace CCTool.Scripts.DataPross.FeatureCheck
{
    /// <summary>
    /// Interaction logic for SearchHole.xaml
    /// </summary>
    public partial class SearchHole : ArcGIS.Desktop.Framework.Controls.ProWindow
    {
        // 工具设置标签
        readonly string toolSet = "SearchHole";

        public SearchHole()
        {
            InitializeComponent();

            // 初始化参数选项
            txt_miniArea.Text = BaseTool.ReadValueFromReg(toolSet, "miniArea", "100");
            cb_miniArea.IsChecked = BaseTool.ReadValueFromReg(toolSet, "checkMiniArea", "false").ToBool();
        }

        // 定义一个进度框
        private ProcessWindow processwindow = null;
        string tool_name = "查找内空洞";

        private async void btn_go_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                // 获取指标
                string layerName = combox_fc.ComboxText();
                double miniArea = txt_miniArea.Text.ToDouble();
                bool checkMiniArea = (bool)cb_miniArea.IsChecked;

                string gdbPath = Project.Current.DefaultGeodatabasePath;

                // 判断参数是否选择完全
                if (layerName == "")
                {
                    MessageBox.Show("有必选参数未填写！");
                    return;
                }
                if (miniArea <= 0 && checkMiniArea == true)
                {
                    MessageBox.Show("如果勾选按最小面积查找，请填写大于0的数字");
                    return;
                }

                // 写入本地
                BaseTool.WriteValueToReg(toolSet, "miniArea", miniArea);
                BaseTool.WriteValueToReg(toolSet, "checkMiniArea", checkMiniArea);

                // 打开进度框
                ProcessWindow pw = UITool.OpenProcessWindow(processwindow, tool_name);
                pw.AddMessageTitle(tool_name);

                Close();

                await QueuedTask.Run(() =>
                {
                    pw.AddMessageStart("获取参数");

                    string outName = $@"{layerName}_查找内空洞";
                    string outPath = $@"{gdbPath}\{outName}";

                    string message = checkMiniArea ? $"查找符合条件的图斑：小于{miniArea}平方米的内空洞" : "查找符合条件的图斑：所有内空洞";
                    pw.AddMessageMiddle(20, message);

                    // 用来存放符合条件的OID，字符串形式
                    string OIDs = "";
                    int polygonCount = 0;
                    // 获取图层的要素类
                    using FeatureClass featureClass = layerName.TargetFeatureClass();
                    using RowCursor rowCursor = featureClass.Search();
                    while (rowCursor.MoveNext())
                    {
                        using Feature feature = rowCursor.Current as Feature;
                        // OID值
                        long OID = feature.GetObjectID();

                        Polygon polygon = feature.GetShape() as Polygon;
                        // 获取面要素的所有点（内外环）
                        List<List<MapPoint>> mapPoints = polygon.MapPointsFromPolygon();

                        // 挑选合适的
                        foreach (List<MapPoint> mapPoint in mapPoints)
                        {
                            // 判断顺逆时针
                            bool isClockwise = mapPoint.IsColckwise();
                            if (!isClockwise)
                            {
                                // 计算面积
                                Polygon hole = PolygonBuilderEx.CreatePolygon(mapPoint);
                                double holeArea = Math.Abs(hole.Area);
                                // 检查面积是否小于设定的最小面积
                                if (!checkMiniArea || (checkMiniArea && holeArea <= miniArea))
                                {
                                    OIDs += $"{OID},";
                                    polygonCount++;    // 计数
                                    break;
                                }
                            }
                        }

                    }

                    // 看下是否有符合条件的图斑
                    if (polygonCount == 0)
                    {
                        pw.AddMessageMiddle(20, $"没有符合条件的图斑。", Brushes.Red);
                    }
                    else
                    {
                        pw.AddMessageMiddle(20, $"提取符合条件的图斑，共计{polygonCount}个。");
                        string oidField = layerName.TargetIDFieldName();
                        // 示例："OBJECTID IN (2, 3, 4, 5)"
                        string sql = $"{oidField} IN ({OIDs[..^1]})";
                        // 选择
                        Arcpy.Select(layerName, outPath, sql, true);
                    }

                });

                pw.AddMessageEnd();
            }
            catch (Exception ee)
            {
                MessageBox.Show(ee.Message + ee.StackTrace);
                return;
            }
        }

        private void btn_help_Click(object sender, RoutedEventArgs e)
        {
            string url = "https://blog.csdn.net/xcc34452366/article/details/148828901";
            UITool.Link2Web(url);
        }

        private void combox_fc_DropDown(object sender, EventArgs e)
        {
            UITool.AddFeatureLayersToComboxPlus(combox_fc, "PP");
        }
    }
}
