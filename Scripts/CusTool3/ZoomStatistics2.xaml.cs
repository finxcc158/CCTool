using ArcGIS.Core.Data;
using ArcGIS.Desktop.Core;
using ArcGIS.Desktop.Framework.Threading.Tasks;
using ArcGIS.Desktop.Mapping;
using Aspose.Cells;
using Aspose.Words.Fields;
using CCTool.Scripts.Manager;
using CCTool.Scripts.ToolManagers;
using CCTool.Scripts.ToolManagers.Extensions;
using CCTool.Scripts.ToolManagers.Managers;
using NPOI.OpenXmlFormats.Vml;
using NPOI.SS.Formula.Functions;
using NPOI.SS.UserModel;
using System;
using System.Collections.Generic;
using System.Linq;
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
using FieldType = ArcGIS.Core.Data.FieldType;
using Row = ArcGIS.Core.Data.Row;
using Table = ArcGIS.Core.Data.Table;

namespace CCTool.Scripts.CusTool3
{
    /// <summary>
    /// Interaction logic for ZoomStatistics2.xaml
    /// </summary>
    public partial class ZoomStatistics2 : ArcGIS.Desktop.Framework.Controls.ProWindow
    {
        // 工具设置标签
        readonly string toolSet = "ZoomStatistics2";

        public ZoomStatistics2()
        {
            InitializeComponent();

            // 工程默认文件夹位置
            textFolder.Text = BaseTool.ReadValueFromReg(toolSet, "outputFolder");
        }

        // 定义一个进度框
        private ProcessWindow processwindow = null;
        string tool_name = "多图层分区相交标记(lan)";


        private void combox_zoom_DropDown(object sender, EventArgs e)
        {
            UITool.AddFeatureLayersToComboxPlus(combox_zoom, "All");
        }

        private void openFolderButton_Click(object sender, RoutedEventArgs e)
        {
            textFolder.Text = UITool.OpenDialogFolder();
        }

        private async void btn_go_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                // 获取参数
                string zoom = combox_zoom.ComboxText();
                string outputFolder = textFolder.Text;

                // 获取参数listbox
                List<string> fieldNames = UITool.GetTextFromListBox(listbox_field);
                List<string> targetFeatureClasses = UITool.GetTextFromListBox(listbox_targetFeature);

                // 统计字段拼合
                string fieldString = "";
                foreach (string fieldName in fieldNames)
                {
                    fieldString += $"{fieldName};";
                }
                fieldString = fieldString[..^1];

                // 默认数据库位置
                var defGDB = Project.Current.DefaultGeodatabasePath;
                // 工程默认文件夹位置
                string folder_path = Project.Current.HomeFolderPath;

                // 判断参数是否选择完全
                if (zoom == "" || outputFolder == "" || fieldNames.Count == 0 || targetFeatureClasses.Count == 0)
                {
                    MessageBox.Show("有必选参数为空！！！");
                    return;
                }

                // 写入本地
                BaseTool.WriteValueToReg(toolSet, "outputFolder", outputFolder);

                // 打开进度框
                ProcessWindow pw = UITool.OpenProcessWindow(processwindow, tool_name);
                pw.AddMessageTitle(tool_name);

                Close();
                await QueuedTask.Run(() =>
                {
                    pw.AddMessageStart("检查数据");
                    // 检查数据
                    List<string> errs = CheckData(zoom, fieldNames);
                    // 打印错误
                    if (errs.Count > 0)
                    {
                        foreach (var err in errs)
                        {
                            pw.AddMessageMiddle(10, err, Brushes.Red);
                        }
                        return;
                    }

                    pw.AddMessageMiddle(10, "初始化excel表格");

                    // 初始化输出路径
                    string outPath = $@"{outputFolder}\相交统计结果";
                    DirTool.CreateFolder(outPath);
                    string gdbName = "临时数据库";
                    string gdbPath = $@"{outPath}\{gdbName}.gdb";
                    Arcpy.CreateFileGDB(outPath, gdbName);

                    // 复制嵌入资源中的Excel文件
                    string excelPath = $@"{outPath}\统计表.xlsx";
                    DirTool.CopyResourceFile(@"CCTool.Data.Excel.多图层统计模板.xlsx", excelPath);

                    // 先汇总统计一下所有的行
                    string zoom_table = $@"{defGDB}\zoom_table";
                    string IDField = zoom.TargetIDFieldName();
                    Arcpy.Statistics(zoom, zoom_table, $"{IDField} SUM", fieldString);
                    // 写入行和列
                    ExcelWriteRows(excelPath, zoom_table, fieldNames, targetFeatureClasses);

                    
                    pw.AddMessageMiddle(20, "统计数据");

                    string statistics_table = $@"{defGDB}\statistics";

                    foreach (string targetFeatureClass in targetFeatureClasses)
                    {
                        pw.AddMessageMiddle(5, $"       统计项：{targetFeatureClass}", Brushes.Gray);

                        // 相交
                        string intersect = $@"{gdbPath}\{zoom}_{targetFeatureClass}_相交";
                        Arcpy.Intersect( new List<string>() { zoom, targetFeatureClass }, intersect);

                        // 汇总
                        Arcpy.Statistics(intersect, statistics_table, $"{fieldNames[0]} COUNT", fieldString);

                        // 写入统计项
                        ExcelWriteSta(excelPath, statistics_table, targetFeatureClass, fieldNames);
                    }

                    // 删除中间数据
                    Arcpy.Delect(zoom_table);
                    Arcpy.Delect(statistics_table);
                });

                pw.AddMessageEnd();
            }
            catch (Exception ee)
            {
                MessageBox.Show(ee.Message + ee.StackTrace);
                return;
            }
        }

        private void ExcelWriteRows(string excel_path, string zoom_table, List<string> fieldNames, List<string> targetFeatureClasses)
        {
            // 获取工作薄、工作表
            string excelFile = ExcelTool.GetPath(excel_path);
            int sheetIndex = ExcelTool.GetSheetIndex(excel_path);
            // 打开工作薄
            Workbook wb = ExcelTool.OpenWorkbook(excelFile);
            // 打开工作表
            Worksheet sheet = wb.Worksheets[sheetIndex];
            // 获取cells
            Cells cells = sheet.Cells;
            // 插入列
            for (int i = 0; i < targetFeatureClasses.Count; i++)
            {
                if (i > 0)
                {
                    cells.CopyColumn(cells, 1, i + 1);
                }
                cells[0, i + 1].Value = targetFeatureClasses[i];
            }

            for (int i = 0; i < fieldNames.Count; i++)
            {
                if (i > 0)
                {
                    cells.InsertColumn(i);
                }
                cells[0, i].Value = fieldNames[i];
            }

            // 写入行
            using Table table = zoom_table.TargetTable();
            using RowCursor rowCursor = table.Search();
            int index = 1;
            while (rowCursor.MoveNext())
            {
                // 复制行
                if (index > 1)
                {
                    cells.CopyRow(cells, 1, index);
                }

                using Row row = rowCursor.Current;
                List<string> valueList = new List<string>();
                foreach (string fieldName in fieldNames)
                {
                    valueList.Add(row[fieldName].ToString());
                }
                if (valueList[0] != "")
                {
                    // 写入
                    for (int i = 0; i < fieldNames.Count; i++)
                    {
                        cells[index, i].Value = valueList[i];
                    }
                }
                index++;
            }


            // 保存
            wb.Save(excelFile);
            wb.Dispose();
        }


        private void ExcelWriteSta(string excel_path, string Identity_table, string targetFeatureClass, List<string> fieldNames)
        {
            // 获取工作薄、工作表
            string excelFile = ExcelTool.GetPath(excel_path);
            int sheetIndex = ExcelTool.GetSheetIndex(excel_path);
            // 打开工作薄
            Workbook wb = ExcelTool.OpenWorkbook(excelFile);
            // 打开工作表
            Worksheet sheet = wb.Worksheets[sheetIndex];
            // 获取cells
            Cells cells = sheet.Cells;

            // 找出指定列
            int initCol = 0;
            for (int i = 0; i <= cells.MaxDataColumn; i++)
            {
                if (cells[0, i].StringValue == targetFeatureClass)
                {
                    initCol = i;
                }
            }

            // 写入行
            using Table table = Identity_table.TargetTable();
            using RowCursor rowCursor = table.Search();
            int index = 1;
            while (rowCursor.MoveNext())
            {
                using Row row = rowCursor.Current;

                // 计数值
                long featureCount = row["FREQUENCY"].ToString().ToLong();

                // 当前行的值
                List<string> valueList = new();
                foreach (string fieldName in fieldNames)
                {
                    valueList.Add(row[fieldName].ToString());
                }
                // excel行的值
                for (int i = 0; i <= cells.MaxDataRow; i++)
                {
                    // 符号要求的行
                    int initRow = 0;

                    List<string> cellValues = new();
                    for (int j = 0; j < fieldNames.Count; j++)
                    {
                        cellValues.Add(cells[i, j].StringValue);
                    }
                    // 判断是否完全符合
                    bool isEqul = true;
                    for (int k = 0; k < cellValues.Count; k++)
                    {
                        if (cellValues[k] != valueList[k])
                        {
                            isEqul = false;
                            break;
                        }
                        initRow = i;
                    }

                    // 如果符号，就写入
                    if (isEqul)
                    {
                        cells[initRow, initCol].Value = "√";
                    }
                }

                index++;
            }

            // 保存
            wb.Save(excelFile);
            wb.Dispose();
        }


        private void btn_help_Click(object sender, RoutedEventArgs e)
        {
            string url = "https://blog.csdn.net/xcc34452366/article/details/149858697";
            UITool.Link2Web(url);
        }

        private void combox_zoomField_DropClose(object sender, EventArgs e)
        {
            string zoomField = combox_zoomField.ComboxText();

            var list = UITool.GetTextFromListBox(listbox_field);

            if (!list.Contains(zoomField))
            {
                listbox_field.Items.Add(zoomField);
            }
        }

        private void combox_zoomField_DropDown(object sender, EventArgs e)
        {
            string zoom = combox_zoom.ComboxText();
            if (zoom != "")
            {
                UITool.AddTextFieldsToComboxPlus(combox_zoom.ComboxText(), combox_zoomField);
            }
        }

        private void combox_sta_DropClose(object sender, EventArgs e)
        {
            try
            {
                string sta_fc = combox_sta.ComboxText();

                var list = UITool.GetTextFromListBox(listbox_targetFeature);

                if (!list.Contains(sta_fc))
                {
                    listbox_targetFeature.Items.Add(sta_fc);
                }
            }
            catch (Exception ee)
            {
                MessageBox.Show(ee.Message + ee.StackTrace);
                return;
            }

        }

        private void combox_sta_DropDown(object sender, EventArgs e)
        {
            UITool.AddFeatureLayersToComboxPlus(combox_sta, "All");
        }

        private void btn_fcCanser_Click(object sender, RoutedEventArgs e)
        {
            // 获取ListBox的Items集合
            var items = listbox_targetFeature.Items;
            // 从Items集合中移除选定的项
            var selectedItem = listbox_targetFeature.SelectedItem;
            items.Remove(selectedItem);
        }

        private void btn_fieldCanser_Click(object sender, RoutedEventArgs e)
        {

            // 获取ListBox的Items集合
            var items = listbox_field.Items;
            // 从Items集合中移除选定的项
            var selectedItem = listbox_field.SelectedItem;
            items.Remove(selectedItem);

        }

        private void btn_fieldUp_Click(object sender, RoutedEventArgs e)
        {
            // 获取选定项的索引
            int selectedIndex = listbox_field.SelectedIndex;

            if (selectedIndex > 0)
            {
                // 获取ListBox的Items集合
                var items = listbox_field.Items;
                // 从Items集合中移除选定的项
                var selectedItem = listbox_field.SelectedItem;
                items.Remove(selectedItem);
                // 在前一个位置重新插入选定的项
                items.Insert(selectedIndex - 1, selectedItem);
                // 更新ListBox的选定项
                listbox_field.SelectedItem = selectedItem;
            }
        }

        private void btn_fieldDown_Click(object sender, RoutedEventArgs e)
        {
            // 获取选定项的索引
            int selectedIndex = listbox_field.SelectedIndex;

            if (selectedIndex < listbox_field.Items.Count - 1)
            {
                // 获取ListBox的Items集合
                var items = listbox_field.Items;
                // 从Items集合中移除选定的项
                var selectedItem = listbox_field.SelectedItem;
                items.Remove(selectedItem);
                // 在前一个位置重新插入选定的项
                items.Insert(selectedIndex + 1, selectedItem);
                // 更新ListBox的选定项
                listbox_field.SelectedItem = selectedItem;
            }
        }

        private void btn_fcUp_Click(object sender, RoutedEventArgs e)
        {
            // 获取选定项的索引
            int selectedIndex = listbox_targetFeature.SelectedIndex;

            if (selectedIndex > 0)
            {
                // 获取ListBox的Items集合
                var items = listbox_targetFeature.Items;
                // 从Items集合中移除选定的项
                var selectedItem = listbox_targetFeature.SelectedItem;
                items.Remove(selectedItem);
                // 在前一个位置重新插入选定的项
                items.Insert(selectedIndex - 1, selectedItem);
                // 更新ListBox的选定项
                listbox_targetFeature.SelectedItem = selectedItem;
            }
        }

        private void btn_fcDown_Click(object sender, RoutedEventArgs e)
        {
            // 获取选定项的索引
            int selectedIndex = listbox_targetFeature.SelectedIndex;

            if (selectedIndex < listbox_targetFeature.Items.Count - 1)
            {
                // 获取ListBox的Items集合
                var items = listbox_targetFeature.Items;
                // 从Items集合中移除选定的项
                var selectedItem = listbox_targetFeature.SelectedItem;
                items.Remove(selectedItem);
                // 在前一个位置重新插入选定的项
                items.Insert(selectedIndex + 1, selectedItem);
                // 更新ListBox的选定项
                listbox_targetFeature.SelectedItem = selectedItem;
            }
        }

        private List<string> CheckData(string fc, List<string> fieldNames)
        {
            List<string> result = new List<string>();

            // 检查字段值是否为空【ZLDWDM,ZLDWMC】
            string fieldEmptyResult = CheckTool.CheckFieldValueSpace(fc, fieldNames);
            if (fieldEmptyResult != "")
            {
                result.Add(fieldEmptyResult);
            }

            return result;
        }
    }
}
