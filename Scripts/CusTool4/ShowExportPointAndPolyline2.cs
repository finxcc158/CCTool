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
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CCTool.Scripts.CusTool4
{
    internal class ShowExportPointAndPolyline2 : Button
    {

        private ExportPointAndPolyline2 _exportpointandpolyline2 = null;

        protected override void OnClick()
        {
            //already open?
            if (_exportpointandpolyline2 != null)
                return;
            _exportpointandpolyline2 = new ExportPointAndPolyline2();
            _exportpointandpolyline2.Owner = FrameworkApplication.Current.MainWindow;
            _exportpointandpolyline2.Closed += (o, e) => { _exportpointandpolyline2 = null; };
            _exportpointandpolyline2.Show();
            //uncomment for modal
            //_exportpointandpolyline2.ShowDialog();
        }

    }
}
