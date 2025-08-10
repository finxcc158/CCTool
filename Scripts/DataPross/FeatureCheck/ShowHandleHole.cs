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

namespace CCTool.Scripts.DataPross.FeatureCheck
{
    internal class ShowHandleHole : Button
    {

        private HandleHole _handlehole = null;

        protected override void OnClick()
        {
            //already open?
            if (_handlehole != null)
                return;
            _handlehole = new HandleHole();
            _handlehole.Owner = FrameworkApplication.Current.MainWindow;
            _handlehole.Closed += (o, e) => { _handlehole = null; };
            _handlehole.Show();
            //uncomment for modal
            //_handlehole.ShowDialog();
        }

    }
}
