using Dotools;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace Windows_Services_Installer
{
    public partial class frmMain : Form
    {
        frmStart StartForm = new frmStart();
        frmInitializeFiles InitializeFilesForm = new frmInitializeFiles();
        frmFinish FinishForm = new frmFinish();

        struct stInstallInfo
        {
            public string OldServicePath { get; set; }
            public string NewServicePath { get; set; }
            public string ServiceName { get; set; }
            public string InstallUtilPath { get; set; }
        }

        private stInstallInfo InstallInfo;

        public frmMain()
        {
            InitializeComponent();
        }

        public bool ValidateServicePath(string servicePath)
        {
            if (string.IsNullOrWhiteSpace(servicePath))
            {
                MessageBox.Show("مسار الخدمة فارغ");
                return false;
            }

            try
            {
                servicePath = Path.GetFullPath(servicePath);
            }
            catch
            {
                MessageBox.Show("صيغة المسار غير صحيحة");
                return false;
            }

            if (!File.Exists(servicePath))
            {
                MessageBox.Show("الملف غير موجود");
                return false;
            }

            if (Path.GetExtension(servicePath).ToLower() != ".exe")
            {
                MessageBox.Show("الملف ليس exe");
                return false;
            }

            try
            {
                using (var stream = File.Open(servicePath, FileMode.Open, FileAccess.Read))
                {
                }
            }
            catch (UnauthorizedAccessException)
            {
                MessageBox.Show("لا يوجد صلاحية للوصول إلى الملف");
                return false; // ✔️ تصحيح
            }

            bool isService = false;

            try
            {
                var assembly = Assembly.LoadFrom(servicePath);

                foreach (var type in assembly.GetTypes())
                {
                    if (type.BaseType != null &&
                        type.BaseType.FullName == "System.ServiceProcess.ServiceBase")
                    {
                        isService = true;
                        break;
                    }
                }
            }
            catch
            {
                MessageBox.Show("لا يمكن تحليل الملف");
                return false;
            }

            if (!isService)
            {
                MessageBox.Show("الملف ليس Windows Service");
                return false;
            }

            return true;
        }

        private void frmMain_Load(object sender, EventArgs e)
        {
            ucTabControl1.SetForm(StartForm);
            ucTabControl1.SetForm(InitializeFilesForm, InitializeFilesForm.frmInitializeFiles_Load);
            ucTabControl1.SetForm(FinishForm);

            InitializeFilesForm.InitializeCompleted += InitializeFilesForm_InitializeCompleted;
        }

        private void InitializeFilesForm_InitializeCompleted(object sender, frmInitializeFiles.InstallInfoEventArgs e)
        {
            InstallInfo.OldServicePath = e.OldServicePath;
            InstallInfo.NewServicePath = e.NewServicePath;
            InstallInfo.ServiceName = e.ServiceName;
            InstallInfo.InstallUtilPath = e.InstallUtilPath;
        }

        private void btnNext_Click(object sender, EventArgs e)
        {
            ucTabControl1.TabProperties.SelectTab(1);
            btnBack.Enabled = true;
            btnInstall.Visible = true;
            btnNext.Visible = false;
        }

        private void btnCancel_Click(object sender, EventArgs e)
        {
            this.Close();
        }

        private void btnBack_Click(object sender, EventArgs e)
        {
            ucTabControl1.TabProperties.SelectTab(0);
            btnBack.Enabled = false;
            btnNext.Visible = true;
            btnInstall.Visible = false;
        }

        private void InstallService()
        {
            string command =
                   $" cd \"{InstallInfo.NewServicePath}\" && " +
                   $"\"{InstallInfo.InstallUtilPath}\" \"{InstallInfo.ServiceName}\"";

            Process process = new Process();
            process.StartInfo.FileName = "cmd.exe";
            process.StartInfo.Arguments = $"/C {command}";
            process.StartInfo.Verb = "runas"; // لتشغيل كمسؤول
            process.StartInfo.UseShellExecute = true;
            process.StartInfo.CreateNoWindow = true;

            try
            {
                process.Start();
            }
            catch (Exception ex)
            {
                clsEventLogger.WriteEntryInApplicationLog(ex.Message, EventLogEntryType.Error);
            }
        }

        private void CopyServiceFilesToNewFolder()
        {
            try
            {
                clsDirectoryExplorer.CreateDirectory(InstallInfo.NewServicePath);

                string[] Files = Directory.GetFiles(InstallInfo.OldServicePath);

                foreach (string F in Files)
                {
                    File.Copy(F, Path.Combine(InstallInfo.NewServicePath, F.Substring(F.LastIndexOf("\\") + 1)));
                }
            }
            catch (Exception ex)
            {
                clsEventLogger.WriteEntryInApplicationLog(ex.Message, EventLogEntryType.Error);
            }
        }

        private void btnInstall_Click(object sender, EventArgs e)
        {
            if (!ValidateServicePath(InstallInfo.OldServicePath))
                return;

            CopyServiceFilesToNewFolder();
            InstallService();

            btnBack.Enabled = false;
            btnInstall.Visible = false;
            btnNext.Visible = false;
            btnCancel.Enabled = false;
            btnFinish.Visible = true;

            ucTabControl1.TabProperties.SelectTab(2);
        }

        private void btnFinish_Click(object sender, EventArgs e)
        {
            this.Close();
        }
    }
}
