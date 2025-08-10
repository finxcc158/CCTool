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

namespace CCTool.Scripts.DataPross.FeatureClasses
{
    internal class ShowSearchNarrow : Button
{

    private SearchNarrow _searchnarrow = null;

    protected override void OnClick()
    {
        //already open?
        if (_searchnarrow != null)
            return;
        _searchnarrow = new SearchNarrow();
        _searchnarrow.Owner = FrameworkApplication.Current.MainWindow;
        _searchnarrow.Closed += (o, e) => { _searchnarrow = null; };
        _searchnarrow.Show();
         //uncomment for modal
         //_searchnarrow.ShowDialog();
}

}
}
