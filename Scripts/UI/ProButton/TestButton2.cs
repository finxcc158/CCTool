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
    internal class TestButton2 : Button
    {

        // 定义一个进度框
        private ProcessWindow processwindow = null;

        protected override async void OnClick()
        {

            // 获取参数
            string def_folder = Project.Current.HomeFolderPath;     // 工程默认文件夹位置
            string def_gdb = Project.Current.DefaultGeodatabasePath;    // 工程默认数据库

            string yd = "现状用地_Mul"; // 要进行平差的要素类
            string area = "范围线"; // 面积范围要素类
            string out_fc = def_gdb + @"\clipfc_sort"; // 输出的平差结果要素类
            string areaType = "投影"; // 面积类型（投影/图斑）

            try
            {
                // 打开进度框
                ProcessWindow pw = UITool.OpenProcessWindow(processwindow, "进度");
                pw.AddMessageTitle("XXX");

                await QueuedTask.Run(() =>
                {
                    pw.AddMessageStart("检查数据");

                    AdjustmentPlus(yd, area, out_fc, areaType, "公顷", 4);

                });


                pw.AddMessageMiddle(100, "工具执行结束", Brushes.Blue);
            }
            catch (Exception ee)
            {
                MessageBox.Show(ee.Message + ee.StackTrace);
                return;
            }
        }

        // 裁剪平差计算
        private string AdjustmentPlus(string yd, string area, string clipfc_sort, string area_type = "投影", string unit = "平方米", int digit = 2, string mjField = "")
        {
            string def_gdb = Project.Current.DefaultGeodatabasePath;
            string area_line = def_gdb + @"\area_line";
            string yd_updata = def_gdb + @"\yd_updata";

            // 单位系数设置
            double unit_xs = unit switch
            {
                "平方米" => 1.0,
                "公顷" => 10000.0,
                "平方公里" => 1000000.0,
                "亩" => 666.66667,
                _ => 1.0
            };
            // 面积类型
            string calAreaType = area_type switch
            {
                "投影" => "shape.area",
                "图斑" => "shape.geodesicarea",
                _ => "shape.area"
            };

            // 添加保存面积的字段
            string calField = "PCMJ";
            Arcpy.AddField(yd, calField, "DOUBLE");
            Arcpy.AddField(area, calField, "DOUBLE");
            // 计算范围要素的面积
            Arcpy.CalculateField(area, calField, $"round(!{calAreaType}!/{unit_xs},{digit})");
            // 计算用地要素的面积
            if (mjField != "")
            {
                Arcpy.CalculateField(yd, calField, $"!{mjField}!");
            }
            else
            {
                Arcpy.CalculateField(yd, calField, $"round(!{calAreaType}!/{unit_xs},{digit})");
            }

            // 空间连接，找出变化图斑（即需要平差的图斑）
            string bjField = "BZID";
            string oid = area.TargetIDFieldName(); // 获取OID字段名
            Arcpy.AddField(area, bjField, "TEXT");
            Arcpy.CalculateField(area, bjField, $"!{oid}!");

            Arcpy.FeatureToLine(area, area_line);
            Arcpy.SpatialJoin(yd, area_line, yd_updata);

            // 排序
            Arcpy.Sort(yd_updata, clipfc_sort, "Shape_Area DESCENDING", "UR");


            // 对范围图斑逐个进行平差
            using FeatureClass featureClass_area = area.TargetFeatureClass();

            // 汇总变化图斑的面积
            using (RowCursor rowCursor_area = featureClass_area.Search())
            {
                while (rowCursor_area.MoveNext()) 
                {
                    using Row row_area = rowCursor_area.Current;
                    string bjID = row_area[bjField].ToString();

                    // 获取用地和范围的总面积
                    string sql = $"{bjField} = '{bjID}'";
                    double mj_yd = GisTool.GetFieldTotalFromPath(clipfc_sort, calField, sql);
                    double mj_area = GisTool.GetFieldTotalFromPath(area, calField, sql);

                    // 面积差值
                    double dif_mj = Math.Round(Math.Round(mj_area, digit) - Math.Round(mj_yd, digit), digit);

                    double area_total = 0;

                    var queryFilter = new QueryFilter();
                    queryFilter.WhereClause = sql;

                    // 针对用地图斑进行处理
                    using FeatureClass featureClass = clipfc_sort.TargetFeatureClass();
                    using RowCursor rowCursor = featureClass.Search(queryFilter, false);
                    while (rowCursor.MoveNext())
                    {
                        using Row row = rowCursor.Current;
                        string ID = row[bjField].ToString();

                        area_total += row[calField].ToString().ToDouble();

                    }

                    // 第一轮平差
                    double area_pc_1 = 0;
                    using (RowCursor rowCursor1 = featureClass.Search(queryFilter, false))
                    {
                        while (rowCursor1.MoveNext())
                        {
                            using Row row = rowCursor1.Current;

                            double area_1 = row[calField].ToString().ToDouble();
                            // 单个图斑需要平差的值
                            double area_pc = Math.Round(area_1 / area_total * dif_mj, digit);
                            area_pc_1 += area_pc;
                            // 面积平差
                            row[calField] = area_1 + area_pc;

                            row.Store();
                        }
                    }
                    // 计算剩余平差面积，进行第二轮平差
                    double area_total_next = Math.Round(dif_mj - area_pc_1, digit);
                    using RowCursor rowCursor2 = featureClass.Search(queryFilter, false);
                    while (rowCursor2.MoveNext())
                    {
                        using Row row = rowCursor2.Current;
                        // 最小平差值
                        double diMin = Math.Round(Math.Pow(0.1, digit), digit);

                        double area_2 = row[calField].ToString().ToDouble();
                        // 面积平差
                        if (area_total_next > 0)
                        {
                            row[calField] = area_2 + diMin;
                            area_total_next -= diMin;
                        }
                        else if (area_total_next < 0)
                        {
                            row[calField] = area_2 - diMin;
                            area_total_next += diMin;
                        }
                        row.Store();
                    }

                }
            }
            
            // 删除中间要素
            List<string> all = new List<string>() { "area_line", "clipfc", "clipfc_sta", "clipfc_updata" };
            foreach (var item in all)
            {
                Arcpy.Delect(def_gdb + @"\" + item);
            }
            // 返回值
            return clipfc_sort;
        }



    }
}

