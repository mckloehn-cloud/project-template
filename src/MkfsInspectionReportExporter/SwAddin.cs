using System;
using System.Runtime.InteropServices;
using SolidWorks.Interop.sldworks;
using SolidWorks.Interop.swconst;
using SolidWorks.Interop.swpublished;
using MkfsInspectionReportExporter.UI;

namespace MkfsInspectionReportExporter
{
    /// <summary>
    /// SolidWorks 2026 COM Add-In entry point.
    /// Registered via <see cref="ComRegisterFunctionAttribute"/> / <see cref="ComUnregisterFunctionAttribute"/>.
    /// </summary>
    [ComVisible(true)]
    [Guid("1A2B3C4D-5E6F-7A8B-9C0D-E1F2A3B4C5D6")]
    [ProgId("MkfsInspectionReportExporter.SwAddin")]
    public class SwAddin : ISwAddin
    {
        private ISldWorks _swApp;
        private int _addinCookie;
        private const int MainCmdGroupId = 100;
        private const int ExportCmdId = 0;

        #region COM Registration

        [ComRegisterFunction]
        public static void RegisterFunction(Type t)
        {
            Microsoft.Win32.RegistryKey hklm = Microsoft.Win32.Registry.LocalMachine;
            string keyPath = $@"SOFTWARE\SolidWorks\AddIns\{{{t.GUID}}}";

            using (var addinKey = hklm.CreateSubKey(keyPath))
            {
                addinKey.SetValue(null, 0); // 0 = not loaded at startup
                addinKey.SetValue("Description", "MKFS Inspection Report Exporter");
                addinKey.SetValue("Title", "MKFS IRE");
            }
        }

        [ComUnregisterFunction]
        public static void UnregisterFunction(Type t)
        {
            string keyPath = $@"SOFTWARE\SolidWorks\AddIns\{{{t.GUID}}}";
            try
            {
                Microsoft.Win32.Registry.LocalMachine.DeleteSubKeyTree(keyPath, throwOnMissingSubKey: false);
            }
            catch { }
        }

        #endregion

        #region ISwAddin

        public bool ConnectToSW(object ThisSW, int Cookie)
        {
            _swApp = (ISldWorks)ThisSW;
            _addinCookie = Cookie;

            _swApp.SetAddinCallbackInfo2(0, this, _addinCookie);

            CreateCommandGroup();

            return true;
        }

        public bool DisconnectFromSW()
        {
            RemoveCommandGroup();
            _swApp = null;
            GC.Collect();
            GC.WaitForPendingFinalizers();
            return true;
        }

        #endregion

        #region Command Group

        private void CreateCommandGroup()
        {
            int[] cmdGroupErr = new int[1];
            ICommandGroup cmdGroup = _swApp.GetCommandManager(_addinCookie)
                .CreateCommandGroup2(
                    MainCmdGroupId,
                    "MKFS",
                    "MKFS Tools",
                    "MKFS Inspection Report Exporter tools",
                    -1,   // position
                    true, // ignorePrevious
                    ref cmdGroupErr);

            int cmdIdx = cmdGroup.AddCommandItem2(
                "Export Inspection Report",
                -1,
                "Export Inspection Report from active drawing",
                "Export Inspection Report",
                0,             // image list index
                nameof(OnExportInspectionReport),
                nameof(OnExportInspectionReportEnable),
                ExportCmdId,
                (int)swCommandItemType_e.swMenuItem | (int)swCommandItemType_e.swToolbarItem);

            cmdGroup.HasToolbar = true;
            cmdGroup.HasMenu = true;
            cmdGroup.Activate();
        }

        private void RemoveCommandGroup()
        {
            _swApp?.GetCommandManager(_addinCookie)
                ?.RemoveCommandGroup2(MainCmdGroupId, false);
        }

        #endregion

        #region Command callbacks

        public void OnExportInspectionReport()
        {
            try
            {
                ModelDoc2 doc = _swApp.IActiveDoc2;
                if (doc == null || doc.GetType() != (int)swDocumentTypes_e.swDocDRAWING)
                {
                    _swApp.SendMsgToUser2(
                        "Please open a SolidWorks Drawing (.SLDDRW) before exporting.",
                        (int)swMessageBoxIcon_e.swMbWarning,
                        (int)swMessageBoxBtn_e.swMbOk);
                    return;
                }

                var orchestrator = new ExportOrchestrator(_swApp, doc);
                orchestrator.Run();
            }
            catch (Exception ex)
            {
                _swApp.SendMsgToUser2(
                    $"Export failed: {ex.Message}",
                    (int)swMessageBoxIcon_e.swMbStop,
                    (int)swMessageBoxBtn_e.swMbOk);
            }
        }

        public int OnExportInspectionReportEnable()
        {
            ModelDoc2 doc = _swApp?.IActiveDoc2;
            if (doc != null && doc.GetType() == (int)swDocumentTypes_e.swDocDRAWING)
                return 1; // enabled
            return 0; // disabled
        }

        #endregion
    }
}
