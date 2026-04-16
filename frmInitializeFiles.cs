using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Configuration;
using System.Windows.Forms;
using Dotools;
using System.IO;
using System.Reflection;

namespace Windows_Services_Installer
{
    public partial class frmInitializeFiles : Form
    {
        public event EventHandler<InstallInfoEventArgs> InitializeCompleted;

        public class InstallInfoEventArgs : EventArgs
        {
            public string OldServicePath {  get; set; }
            public string NewServicePath {  get; set; }
            public string ServiceName { get; set; }
            public string InstallUtilPath { get; set; }

            public InstallInfoEventArgs(string oldServicePath, string newServicePath, string serviceName, string installUtilPath)
            {
                OldServicePath = oldServicePath;
                NewServicePath = newServicePath;
                ServiceName = serviceName;
                InstallUtilPath = installUtilPath;
            }
        }
      
        public string ServiceNameWithExt { get; set; }

        private void InitializePaths()
        {
            clsDirectoryExplorer.CreateDirectory(ConfigurationManager.AppSettings["WinServicesFolderPath"]);

            txtInstallUtilPath.Text = ConfigurationManager.AppSettings["InstallUtilPath"];
        }

        public frmInitializeFiles()
        {
            InitializeComponent();
        }

        private void InitializeInstalledWindowsServicePath()
        {
            try
            {
                string ServiceDotEXEPath = Directory.GetFiles(txtOldServicePath.Text).FirstOrDefault(F => F.Contains(".exe"));

                if (ServiceDotEXEPath != null)
                {
                    ServiceNameWithExt = ServiceDotEXEPath.Substring(ServiceDotEXEPath.LastIndexOf('\\') + 1);

                    string ServiceName = ServiceNameWithExt.Remove(ServiceNameWithExt.LastIndexOf('.'));

                    txtNewServicePath.Text = Path.Combine(ConfigurationManager.AppSettings["WinServicesFolderPath"], ServiceName);

                    groupBox2.Enabled = true;
                }
                else
                {
                    txtOldServicePath.Text = string.Empty;
                    MessageBox.Show("No .exe file was found in the selected folder. Please select the Debug\\Release folder after building the service.", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
            catch (Exception ex)
            {
                clsEventLogger.WriteEntryInApplicationLog(ex.Message, System.Diagnostics.EventLogEntryType.Error);
            }
        }

        private void InvokeInitializeCompletedEvent()
        {
            InstallInfoEventArgs e = new InstallInfoEventArgs(txtOldServicePath.Text, txtNewServicePath.Text,
                ServiceNameWithExt, txtInstallUtilPath.Text);

            InitializeCompleted?.Invoke(this, e);
        }

        private void btnBrows_Click(object sender, EventArgs e)
        {
            using (FolderBrowserDialog folderBrowserDialog = new FolderBrowserDialog())
            {
                if (folderBrowserDialog.ShowDialog() == DialogResult.OK)
                {
                    txtOldServicePath.Text = folderBrowserDialog.SelectedPath;

                    InitializeInstalledWindowsServicePath();
                }
            }

            InvokeInitializeCompletedEvent();
        }

        public void frmInitializeFiles_Load(object sender, EventArgs e)
        {
            InitializePaths();
        }

        
    }
}
