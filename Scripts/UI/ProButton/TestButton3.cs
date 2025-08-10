using ArcGIS.Core.CIM;
using ArcGIS.Core.Data;
using ArcGIS.Core.Geometry;
using ArcGIS.Desktop.Catalog;
using ArcGIS.Desktop.Core;
using ArcGIS.Desktop.Editing;
using ArcGIS.Desktop.Extensions;
using ArcGIS.Desktop.Framework;
using ArcGIS.Desktop.Framework.Contracts;
using ArcGIS.Desktop.Framework.Dialogs;
using ArcGIS.Desktop.Framework.Threading.Tasks;
using ArcGIS.Desktop.Layouts;
using CCTool.Scripts.Manager;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.IO;
using System.Drawing.Imaging;
using Button = ArcGIS.Desktop.Framework.Contracts.Button;
using MessageBox = ArcGIS.Desktop.Framework.Dialogs.MessageBox;
using System.Windows.Forms;
using ArcGIS.Desktop.Mapping;
using Microsoft.Office.Core;
using ArcGIS.Core.Data.DDL;
using FieldDescription = ArcGIS.Core.Data.DDL.FieldDescription;
using Row = ArcGIS.Core.Data.Row;
using ArcGIS.Desktop.Editing.Attributes;
using System.Security.Cryptography;
using ArcGIS.Desktop.Editing.Templates;
using ArcGIS.Core.Internal.CIM;
using System.Windows.Input;
using System.Windows.Media.Media3D;
using System.Net;
using System.Net.Http;
using System.Windows.Media;
using System.Windows.Shapes;
using Path = System.IO.Path;
using ArcGIS.Desktop.Internal.Catalog.Wizards;
using ArcGIS.Desktop.Internal.Layouts.Utilities;
using System.Windows.Documents;
using ActiproSoftware.Windows;
using System.Windows;
using System.Runtime.InteropServices;
using ArcGIS.Desktop.Internal.Mapping.Locate;
using ArcGIS.Desktop.Core.Geoprocessing;
using ArcGIS.Desktop.GeoProcessing;
using Geometry = ArcGIS.Core.Geometry.Geometry;
using Polygon = ArcGIS.Core.Geometry.Polygon;
using ArcGIS.Core.Data.Exceptions;
using Table = ArcGIS.Core.Data.Table;
using SpatialReference = ArcGIS.Core.Geometry.SpatialReference;
using System.Drawing;
using Brushes = System.Windows.Media.Brushes;
using CCTool.Scripts.ToolManagers;
using NPOI.SS.UserModel;
using NPOI.XSSF.UserModel;
using static System.Windows.Forms.MonthCalendar;
using ArcGIS.Core.Data.UtilityNetwork.Trace;
using Aspose.Cells.Drawing;
using NPOI.SS.Formula.Functions;
using NPOI.Util;
using NPOI.XWPF.UserModel;
using Aspose.Cells;
using Aspose.Words;
using CCTool.Scripts.CusTool2;
using CCTool.Scripts.ToolManagers.Managers;
using Document = Aspose.Words.Document;
using CCTool.Scripts.ToolManagers.Extensions;
using NPOI.OpenXmlFormats.Vml;
using static System.Runtime.InteropServices.JavaScript.JSType;
using System.Security.Policy;
using QueryFilter = ArcGIS.Core.Data.QueryFilter;

namespace CCTool.Scripts.UI.ProButton
{
    internal class TestButton3 : Button
    {
        // 定义一个进度框
        private ProcessWindow processwindow = null;

        protected override async void OnClick()
        {

            // 获取参数
            string def_folder = Project.Current.HomeFolderPath;     // 工程默认文件夹位置
            string def_gdb = Project.Current.DefaultGeodatabasePath;    // 工程默认数据库

            try
            {
                // 打开进度框
                ProcessWindow pw = UITool.OpenProcessWindow(processwindow, "进度");
                pw.AddMessageTitle("XXX");

                await QueuedTask.Run(() =>
                {
                    pw.AddMessageStart("检查数据");

                    // 单位系数设置
                    string unit = "公顷";
                    double unit_xs = unit switch
                    {
                        "平方米" => 1,
                        "公顷" => 10000,
                        "平方公里" => 1000000,
                        "亩" => 666.66667,
                        _ => 1,
                    };

                    // 复制嵌入资源中的Excel文件
                    string model = @$"C:\Users\Administrator\Desktop\【模板】用地用海_小类2.xlsx";
                    string excel_path = @$"D:\【工作项目】\【策划项目】\莆田枫亭经济开发区工业提升\2-文本\规划用地.xlsx";

                    if (File.Exists(excel_path))
                    {
                        File.Delete(excel_path);
                    }
                    File.Copy(model, excel_path);

                    // 如果分区域
                    bool isZone = true;
                    string zone = "规划范围";
                    string zoneField = "QKBH";
                    string fc_path = "规划用地";
                    string bmList = "YDFLDM";
                    string areaField = "Shape_Area";
                    int digit = 2;



                    if (isZone)
                    {
                        string clip = $@"{def_gdb}\clip";

                        pw.AddMessageMiddle(20, $"分区域统计");
                        FeatureLayer featureLayer = zone.TargetFeatureLayer();
                        using RowCursor rowCursor = featureLayer.Search();
                        while (rowCursor.MoveNext())
                        {
                            Feature feature = rowCursor.Current as Feature;

                            string dkbh = feature["QKBH"]?.ToString();
                            string dkName = feature["分区名称"]?.ToString();
                            string area = ((double)feature["shape_area"] / 10000).RoundWithFill(2);

                            pw.AddMessageMiddle(0, $"     {dkbh}-{dkName}", Brushes.Gray);

                            // 按目标选择
                            QueryFilter queryFilter = new QueryFilter();
                            queryFilter.WhereClause = $"{zoneField} = '{dkbh}' ";
                            featureLayer.Select(queryFilter);
                            // 按地块裁剪
                            Arcpy.Clip(fc_path, zone, clip);

                            // 汇总大、中、小类
                            Dictionary<string, double> dic = ComboTool.StatisticsPlus(clip, bmList, areaField, "合计", unit_xs);
                            // 指标分割
                            Dictionary<string, double> dict = ComboTool.DecomposeSummary(dic);

                            // 复制sheet
                            ExcelTool.CopySheet(excel_path, "用地用海", dkbh);

                            string excel_sheet = @$"{excel_path}\{dkbh}$";

                            // 汇总用地
                            StatisticsThree(excel_sheet, dict, digit, unit);


                            WriteWord(excel_sheet, dkbh, dkName, area, dict);
                        }

                        // 删除中间数据
                        Arcpy.Delect(clip);
                        // 取消当前选择
                        MapCtlTool.UnSelectAllFeature(zone);
                    }

                    pw.AddMessageMiddle(20, $"全用地统计");
                    if (true)
                    {
                        // 汇总大、中、小类
                        Dictionary<string, double> dic = ComboTool.StatisticsPlus(fc_path, bmList, areaField, "合计", unit_xs);
                        // 指标分割
                        Dictionary<string, double> dict = ComboTool.DecomposeSummary(dic);

                        string excel_sheet = excel_path + @"\用地用海$";

                        // 汇总用地
                        StatisticsThree(excel_sheet, dict, digit, unit);
                    }

                });


                pw.AddMessageMiddle(100, "工具执行结束", Brushes.Blue);
            }
            catch (Exception ee)
            {
                MessageBox.Show(ee.Message + ee.StackTrace);
                return;
            }
        }

        private void WriteWord(string excel_sheet, string dkbh, string dkName, string areaTotal, Dictionary<string, double> dict)
        {
            // 获取工作薄、工作表
            string excelFile = ExcelTool.GetPath(excel_sheet);
            int sheetIndex = ExcelTool.GetSheetIndex(excel_sheet);
            // 打开工作薄
            Workbook wb = ExcelTool.OpenWorkbook(excelFile);
            // 打开工作表
            Worksheet sheet = wb.Worksheets[sheetIndex];

            Cells cells = sheet.Cells;


            double area = 0;
            if (dict.TryGetValue("10", out double value))
            {
                area += value;
            }
            if (dict.TryGetValue("11", out double value2))
            {
                area += value2;
            }
            string pa = (area / areaTotal.ToDouble() * 100).RoundWithFill(2);
            string re = $"{dkbh}({dkName})" + "\r\n" + $"{dkbh}总面积{areaTotal}公顷。" + "\r\n" + $"范围内规划工矿及物流用地面积{area.RoundWithFill(2)}公顷，占所在片区总面积的{pa}%。";
            cells["H2"].Value = re;

            // 保存
            wb.Save(excelFile);
            wb.Dispose();
        }

        // 按小类汇总
        private void StatisticsThree(string excel_sheet, Dictionary<string, double> dict, int digit, string unit)
        {
            // 设置小数位数
            ExcelTool.SetDigit(excel_sheet, new List<int>() { 5 }, 4, digit);

            // 属性映射大类
            ExcelTool.AttributeMapperDouble(excel_sheet, 7, 5, dict, 4);
            // 属性映射中类
            ExcelTool.AttributeMapperDouble(excel_sheet, 8, 5, dict, 4);
            // 属性映射小类
            ExcelTool.AttributeMapperDouble(excel_sheet, 9, 5, dict, 4);
            // 删除0值行
            ExcelTool.DeleteNullRow(excel_sheet, 5, 4);
            // 删除指定列
            ExcelTool.DeleteCol(excel_sheet, new List<int>() { 9, 8, 7 });
            // 改Excel中的单位
            ExcelTool.WriteCell(excel_sheet, 2, 5, $"用地面积({unit})");
        }


    }
}
