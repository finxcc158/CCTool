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
    internal class ShowQJDCExcel2 : Button
    {

        private QJDCExcel2 _qjdcexcel2 = null;

        protected override void OnClick()
        {
            //already open?
            if (_qjdcexcel2 != null)
                return;
            _qjdcexcel2 = new QJDCExcel2();
            _qjdcexcel2.Owner = FrameworkApplication.Current.MainWindow;
            _qjdcexcel2.Closed += (o, e) => { _qjdcexcel2 = null; };
            _qjdcexcel2.Show();
            //uncomment for modal
            //_qjdcexcel2.ShowDialog();
        }

    }
}
