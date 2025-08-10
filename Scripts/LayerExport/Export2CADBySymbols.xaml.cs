using ArcGIS.Core.CIM;
using ArcGIS.Core.Data;
using ArcGIS.Desktop.Framework.Threading.Tasks;
using ArcGIS.Desktop.Internal.Catalog.Wizards.CreateCatalogDataset;
using ArcGIS.Desktop.Internal.Mapping.CommonControls.LayerControls;
using ArcGIS.Desktop.Mapping;
using CCTool.Scripts.Manager;
using CCTool.Scripts.ToolManagers;
using CCTool.Scripts.ToolManagers.Extensions;
using CCTool.Scripts.ToolManagers.Managers;
using netDxf;
using netDxf.Tables;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using System.Windows.Shapes;

namespace CCTool.Scripts.LayerExport
{
    /// <summary>
    /// Interaction logic for Export2CADBySymbols.xaml
    /// </summary>
    public partial class Export2CADBySymbols : ArcGIS.Desktop.Framework.Controls.ProWindow
    {
        // 工具设置标签
        readonly string toolSet = "Export2CADBySymbols";

        public Export2CADBySymbols()
        {
            InitializeComponent();

            // 初始化工具设置
            combox_layer.Text = BaseTool.ReadValueFromReg(toolSet, "layerType", "符号系统的值");
            cb_round.IsChecked = BaseTool.ReadValueFromReg(toolSet, "isRound").ToBool();
            combox_lwLayer.Text = BaseTool.ReadValueFromReg(toolSet, "lwLayerType", "随填充图层");
            txtDxfPath.Text = BaseTool.ReadValueFromReg(toolSet, "dxfPath");
        }

        // 定义一个进度框
        private ProcessWindow processwindow = null;
        string tool_name = "图层带填充图案导出CAD";

        private async void btn_go_click(object sender, RoutedEventArgs e)
        {
            try
            {
                // 获取指标
                string layerType = combox_layer.Text;
                bool isRound = (bool)cb_round.IsChecked;
                string lwLayerType = combox_lwLayer.Text;
                string dxfPath = txtDxfPath.Text;

                // 写入本地
                BaseTool.WriteValueToReg(toolSet, "layerType", layerType);
                BaseTool.WriteValueToReg(toolSet, "isRound", isRound);
                BaseTool.WriteValueToReg(toolSet, "lwLayerType", lwLayerType);
                BaseTool.WriteValueToReg(toolSet, "dxfPath", dxfPath);

                // 打开进度框
                ProcessWindow pw = UITool.OpenProcessWindow(processwindow, tool_name);
                pw.AddMessageTitle(tool_name);

                Close();

                await QueuedTask.Run(() =>
                {
                    // 获取图层
                    FeatureLayer ly = MapView.Active.GetSelectedLayers().FirstOrDefault() as FeatureLayer;

                    // // 获取唯一值图层使用的字段
                    string uniuniqueField = StylxTool.GetUniqueField(ly);

                    // 获取图层符号系统的详细数据
                    Dictionary<string, FeatureSymbolAtt> featureSymbolAtts = StylxTool.GetFeatureLayerSymbolAtt(ly);

                    // 目前dxf如果存在，先删除
                    if (File.Exists(dxfPath))
                    {
                        File.Delete(dxfPath);
                    }

                    // 创建CAD模板
                    CreateCADModel(dxfPath, featureSymbolAtts, layerType);


                    // 添加字段
                    List<string> fieldNames = new List<string>() { "layer", "entity", "color" };
                    foreach (string fieldName in fieldNames)
                    {
                        if (!GisTool.IsHaveFieldInTarget(ly, fieldName))
                        {
                            Arcpy.AddField(ly, fieldName);
                        }
                    }

                    // 填充图案写入
                    WriteCADHatch(ly, featureSymbolAtts, uniuniqueField, layerType, dxfPath);

                    // 范围线写入
                    if (isRound)
                    {
                        WriteCADLine(ly, featureSymbolAtts, uniuniqueField, layerType, lwLayerType, dxfPath);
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

        private void CreateCADModel(string dxfPath, Dictionary<string, FeatureSymbolAtt> featureSymbolAtts, string layerType)
        {
            // 1. 先用 netDxf 创建空dxf并添加图层
            var dxfDoc = new DxfDocument();
            foreach (var att in featureSymbolAtts.Values)
            {
                string layerName = layerType == "符号系统的值" ? att.Value : att.Label;
                string colorStr = att.BackColor; // "R,G,B,A"
                if (!string.IsNullOrEmpty(layerName) && !string.IsNullOrEmpty(colorStr))
                {
                    var colorParts = colorStr.Split(',').Select(s => byte.Parse(s)).ToArray();
                    // 使用RGB真颜色而不是索引颜色
                    var aciColor = new AciColor(colorParts[0], colorParts[1], colorParts[2])
                    {
                        UseTrueColor = true  // 设置为使用RGB真颜色
                    };
                    var layer = new netDxf.Tables.Layer(layerName) { Color = aciColor };
                    if (!dxfDoc.Layers.Contains(layerName))
                        dxfDoc.Layers.Add(layer);
                }
            }
            // 保存空dxf
            dxfDoc.Save(dxfPath);
        }

        private void WriteCADHatch(FeatureLayer ly, Dictionary<string, FeatureSymbolAtt> featureSymbolAtts, string uniuniqueField, string layerType, string dxfPath)
        {
            // 计算字段
            Table table = ly.GetTable();
            using RowCursor rowCursor = table.Search();
            while (rowCursor.MoveNext())
            {
                using Row row = rowCursor.Current;
                // 获取字段值
                string value = row[uniuniqueField]?.ToString();

                // 如果字段值为空，则跳过
                if (string.IsNullOrEmpty(value))
                {
                    continue;
                }

                // 计算目标值
                string layerValue = layerType == "符号系统的值" ? featureSymbolAtts[value].Value : featureSymbolAtts[value].Label;
                row["layer"] = layerValue;

                row["entity"] = "Hatch";

                row.Store();
            }


            // 导出到CAD
            Arcpy.ExportCAD(ly, dxfPath, "DXF_R2004", "Append_To_Existing_Files");
        }

        private void WriteCADLine(FeatureLayer ly, Dictionary<string, FeatureSymbolAtt> featureSymbolAtts, string uniuniqueField, string layerType, string lwLayerType,  string dxfPath)
        {
            // 计算字段
            Table table = ly.GetTable();
            using RowCursor rowCursor = table.Search();
            while (rowCursor.MoveNext())
            {
                using Row row = rowCursor.Current;
                // 获取字段值
                string value = row[uniuniqueField]?.ToString();

                // 如果字段值为空，则跳过
                if (string.IsNullOrEmpty(value))
                {
                    continue;
                }

                // 计算目标值
                string layerValue = layerType == "符号系统的值" ? featureSymbolAtts[value].Value : featureSymbolAtts[value].Label;

                string lwLayerValue = lwLayerType == "随填充图层" ? layerValue : "F-用地边界线";

                row["layer"] = lwLayerValue;

                row["entity"] = "LWPolyline";

                row.Store();
            }


            // 导出到CAD
            Arcpy.ExportCAD(ly, dxfPath, "DXF_R2004", "Append_To_Existing_Files");
        }

        private void btn_help_click(object sender, RoutedEventArgs e)
        {
            string url = "https://blog.csdn.net/xcc34452366/article/details/149689230?spm=1001.2014.3001.5501";
            UITool.Link2Web(url);
        }

        private void openDxfPath_Click(object sender, RoutedEventArgs e)
        {
            txtDxfPath.Text = UITool.SaveDialogDXF();
        }
    }
}
