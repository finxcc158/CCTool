using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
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
using ArcGIS.Desktop.Mapping;

namespace CCTool.Scripts.MiniTool.MTool
{
    internal class ShowString2Pinyin : Button
{

    private String2Pinyin _string2pinyin = null;

    protected override void OnClick()
    {
        //already open?
        if (_string2pinyin != null)
            return;
        _string2pinyin = new String2Pinyin();
        _string2pinyin.Owner = FrameworkApplication.Current.MainWindow;
        _string2pinyin.Closed += (o, e) => { _string2pinyin = null; };
        _string2pinyin.Show();
         //uncomment for modal
         //_string2pinyin.ShowDialog();
}

}
}
