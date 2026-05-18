using System;
using System.IO;
using System.Windows.Forms;

namespace FileExplorerApp
{
    public partial class Form1 : Form
    {
        private SplitContainer splitContainer;
        private TreeView treeViewFolders;
        private ListView listViewFiles;
        private StatusStrip statusStrip;

        public Form1()
        {
            SetupForm();
            LoadComputer();
        }

        private void SetupForm()
        {
            this.Text = "Проводник";
            this.Size = new System.Drawing.Size(900, 600);

            CreateSplitContainer();

            CreateStatusStrip();
        }
        private void CreateSplitContainer()
        {
            splitContainer = new SplitContainer();
            splitContainer.Dock = DockStyle.Fill;
            splitContainer.SplitterDistance = 300;

            treeViewFolders = new TreeView();
            treeViewFolders.Dock = DockStyle.Fill;
            treeViewFolders.AfterSelect += TreeViewFolders_AfterSelect;
            treeViewFolders.BeforeExpand += TreeViewFolders_BeforeExpand;

            listViewFiles = new ListView();
            listViewFiles.Dock = DockStyle.Fill;
            listViewFiles.View = View.Details;
            listViewFiles.FullRowSelect = true;
            listViewFiles.DoubleClick += ListViewFiles_DoubleClick;

            listViewFiles.Columns.Add("Имя", 200);
            listViewFiles.Columns.Add("Тип", 100);
            listViewFiles.Columns.Add("Размер", 100);
            listViewFiles.Columns.Add("Изменен", 150);

            splitContainer.Panel1.Controls.Add(treeViewFolders);
            splitContainer.Panel2.Controls.Add(listViewFiles);
            this.Controls.Add(splitContainer);
        }

        private void CreateStatusStrip()
        {
            statusStrip = new StatusStrip();
            statusStrip.Dock = DockStyle.Bottom;

            var statusLabel = new ToolStripStatusLabel("Готово");
            statusStrip.Items.Add(statusLabel);

            this.Controls.Add(statusStrip);
        }

        private void LoadComputer()
        {
            treeViewFolders.Nodes.Clear();
            listViewFiles.Items.Clear();

            try
            {
                DriveInfo[] allDrives = DriveInfo.GetDrives();

                TreeNode computerNode = new TreeNode("Компьютер");
                computerNode.Tag = "Computer";
                treeViewFolders.Nodes.Add(computerNode);

                foreach (DriveInfo drive in allDrives)
                {
                    if (drive.IsReady)
                    {
                        string driveName = $"{drive.Name} ({drive.VolumeLabel})";
                        TreeNode driveNode = new TreeNode(driveName);
                        driveNode.Tag = drive.RootDirectory.FullName;

                        driveNode.Nodes.Add(new TreeNode());

                        computerNode.Nodes.Add(driveNode);
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки дисков: {ex.Message}", "Ошибка",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void TreeViewFolders_BeforeExpand(object sender, TreeViewCancelEventArgs e)
        {
            if (e.Node.Nodes.Count == 1 && e.Node.Nodes[0].Text == "")
            {
                e.Node.Nodes.Clear();
                LoadSubFolders(e.Node);
            }
        }

        private void LoadSubFolders(TreeNode parentNode)
        {
            if (parentNode.Tag == null || parentNode.Tag.ToString() == "Computer")
                return;

            string parentPath = parentNode.Tag.ToString();

            try
            {
                string[] folders = Directory.GetDirectories(parentPath);

                foreach (string folder in folders)
                {
                    string folderName = Path.GetFileName(folder);
                    TreeNode folderNode = new TreeNode(folderName);
                    folderNode.Tag = folder;

                    try
                    {
                        if (Directory.GetDirectories(folder).Length > 0)
                        {
                            folderNode.Nodes.Add(new TreeNode());
                        }
                    }
                    catch { }

                    parentNode.Nodes.Add(folderNode);
                }
            }
            finally { }
        }

        private void TreeViewFolders_AfterSelect(object sender, TreeViewEventArgs e)
        {
            if (e.Node.Tag == null || e.Node.Tag.ToString() == "Computer")
            {
                listViewFiles.Items.Clear();
                return;
            }

            string selectedPath = e.Node.Tag.ToString();
            LoadFolderContents(selectedPath);
        }

        private void LoadFolderContents(string folderPath)
        {
            listViewFiles.Items.Clear();

            try
            {
                string[] folders = Directory.GetDirectories(folderPath);
                foreach (string folder in folders)
                {
                    AddFolderToListView(folder);
                }

                string[] files = Directory.GetFiles(folderPath);
                foreach (string file in files)
                {
                    AddFileToListView(file);
                }

            }
            catch (UnauthorizedAccessException)
            {
                listViewFiles.Items.Add("Нет доступа к этой папке");
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки содержимого: {ex.Message}", "Ошибка",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void AddFolderToListView(string folderPath)
        {
            DirectoryInfo dirInfo = new DirectoryInfo(folderPath);

            ListViewItem item = new ListViewItem(dirInfo.Name);
            item.SubItems.Add("Папка");
            item.SubItems.Add("");
            item.SubItems.Add(dirInfo.LastWriteTime.ToString("dd.MM.yyyy HH:mm"));
            item.Tag = folderPath;
            item.ImageIndex = 0;

            listViewFiles.Items.Add(item);
        }

        private void AddFileToListView(string filePath)
        {
            FileInfo fileInfo = new FileInfo(filePath);

            ListViewItem item = new ListViewItem(fileInfo.Name);
            item.SubItems.Add(Path.GetExtension(filePath).ToUpper() + " файл");
            item.SubItems.Add(FormatFileSize(fileInfo.Length));
            item.SubItems.Add(fileInfo.LastWriteTime.ToString("dd.MM.yyyy HH:mm"));
            item.Tag = filePath;
            item.ImageIndex = 1;

            listViewFiles.Items.Add(item);
        }

        private string FormatFileSize(long bytes)
        {
            string[] sizes = { "B", "KB", "MB", "GB", "TB" };
            double len = bytes;
            int order = 0;

            while (len >= 1024 && order < sizes.Length - 1)
            {
                order++;
                len = len / 1024;
            }

            return string.Format("{0:0.##} {1}", len, sizes[order]);
        }

        private void ListViewFiles_DoubleClick(object sender, EventArgs e)
        {
            if (listViewFiles.SelectedItems.Count == 0)
                return;

            string selectedPath = listViewFiles.SelectedItems[0].Tag?.ToString();

            if (string.IsNullOrEmpty(selectedPath))
                return;

            if (Directory.Exists(selectedPath))
            {
                LoadFolderContents(selectedPath);
            }
            else if (File.Exists(selectedPath))
            {
                try
                {
                    System.Diagnostics.Process.Start(selectedPath);
                }
                catch
                {
                    MessageBox.Show("Не удалось открыть файл", "Ошибка",
                        MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }
            }
        }
    }
}
