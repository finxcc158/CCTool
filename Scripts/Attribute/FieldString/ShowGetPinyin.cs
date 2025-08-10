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

namespace CCTool.Scripts.Attribute.FieldString
{
    internal class ShowGetPinyin : Button
{

    private GetPinyin _getpinyin = null;

    protected override void OnClick()
    {
        //already open?
        if (_getpinyin != null)
            return;
        _getpinyin = new GetPinyin();
        _getpinyin.Owner = FrameworkApplication.Current.MainWindow;
        _getpinyin.Closed += (o, e) => { _getpinyin = null; };
        _getpinyin.Show();
         //uncomment for modal
         //_getpinyin.ShowDialog();
}

}
}
