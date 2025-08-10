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

namespace CCTool.Scripts.LayerExport
{
    internal class ShowExport2CADBySymbols : Button
{

    private Export2CADBySymbols _export2cadbysymbols = null;

    protected override void OnClick()
    {
        //already open?
        if (_export2cadbysymbols != null)
            return;
        _export2cadbysymbols = new Export2CADBySymbols();
        _export2cadbysymbols.Owner = FrameworkApplication.Current.MainWindow;
        _export2cadbysymbols.Closed += (o, e) => { _export2cadbysymbols = null; };
        _export2cadbysymbols.Show();
         //uncomment for modal
         //_export2cadbysymbols.ShowDialog();
}

}
}
