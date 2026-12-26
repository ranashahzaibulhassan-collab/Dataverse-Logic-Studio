using McTools.Xrm.Connection;
using Microsoft.Xrm.Sdk;
using Microsoft.Xrm.Sdk.Messages;
using Microsoft.Xrm.Sdk.Metadata;
using System;
using System.Data;
using System.Xml.Linq;
using System.Drawing;
using System.Linq;
using System.IO;
using System.Windows.Forms;
using Label = System.Windows.Forms.Label;
using XrmToolBox.Extensibility;

namespace Dataverse_Logic_Studio
{
    public partial class MyPluginControl : PluginControlBase
    {
        private static readonly Color Navy = Color.FromArgb(9, 20, 37);
        private static readonly Color PanelColor = Color.FromArgb(20, 37, 61);
        private static readonly Color Blue = Color.FromArgb(0, 76, 174);
        private static readonly Color Line = Color.FromArgb(58, 83, 113);
        private readonly DataGridView grid = new DataGridView();
        private readonly TextBox search = Input("");
        private readonly TextBox table = Input("rhc_project");
        private readonly TextBox display = Input("");
        private readonly TextBox schema = Input("");
        private readonly ComboBox type = new ComboBox();
        private readonly ComboBox required = new ComboBox();
        private readonly Label status = Caption("", 750);
        private readonly Label environment = Caption("Environment  ·  Offline", 330);
        private readonly CheckBox[] flags = { Flag("Searchable"), Flag("Auditing"),
            Flag("Enable for Forms"), Flag("Enable for Views"), Flag("Enable for Quick Create") };
        private readonly string[] types = ("Single Line of Text|Multiple Lines of Text|Choice (Option Set)|" +
            "Multi-Select Choice|Two Options|Lookup|Customer|Owner|Date & Time|Date Only|Time Only|" +
            "Whole Number|Decimal Number|Currency|Percentage|Autonumber|Email|Phone|URL|Image|File|" +
            "Calendar|Duration|OTP|Formula|Rollup|Calculated").Split('|');
        private DataTable columns;
        private DataRow editing;
        private TableLayoutPanel mainLayout;
        private Panel workspace;
        private int connectionVersion;

        public MyPluginControl()
        {
            InitializeComponent();
            toolStripMenu.Hide();
            Name = "DataverseLogicStudio";
        }

        private static TextBox Input(string value)
        {
            return new TextBox { Text = value, Width = 242, BackColor = PanelColor,
                ForeColor = Color.White, BorderStyle = BorderStyle.FixedSingle };
        }

        private static Label Caption(string title, int width = 245)
        {
            return new Label { Text = title, Width = width, Height = 27, AutoEllipsis = true,
                TextAlign = ContentAlignment.MiddleLeft, ForeColor = Color.White };
        }

        private static CheckBox Flag(string title)
        {
            return new CheckBox { Text = title, Width = 242, Height = 25,
                CheckAlign = ContentAlignment.MiddleRight, ForeColor = Color.White };
        }

        private static Button ActionButton(string title, int width, Action click = null, bool active = false)
        {
            var button = new Button { Text = title, Width = width, Height = 34,
                BackColor = active ? Blue : PanelColor, ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat, UseVisualStyleBackColor = false };
            button.FlatAppearance.BorderColor = active ? Color.DeepSkyBlue : Line;
            button.Enabled = click != null;
            if (click != null) button.Click += (s, e) => click();
            return button;
        }

        private static FlowLayoutPanel Strip(bool vertical = false)
        {
            return new FlowLayoutPanel { Dock = DockStyle.Fill, BackColor = Navy,
                FlowDirection = vertical ? FlowDirection.TopDown : FlowDirection.LeftToRight,
                WrapContents = false, AutoScroll = true, Padding = new Padding(4) };
        }

        private void MyPluginControl_Load(object sender, EventArgs e)
        {
            Load -= MyPluginControl_Load;
            AutoScroll = true;
            BackColor = Line;
            var layout = new TableLayoutPanel { ColumnCount = 4, RowCount = 6, Dock = DockStyle.Fill,
                MinimumSize = new Size(1250, 810), Font = new Font("Segoe UI", 9.5f),
                BackColor = Line, ForeColor = Color.White };
            foreach (int width in new[] { 185, 286, 0, 280 })
                layout.ColumnStyles.Add(width == 0 ? new ColumnStyle(SizeType.Percent, 100) :
                    new ColumnStyle(SizeType.Absolute, width));
            foreach (int height in new[] { 58, 66, 52, 54, 0, 43 })
                layout.RowStyles.Add(height == 0 ? new RowStyle(SizeType.Percent, 100) :
                    new RowStyle(SizeType.Absolute, height));

            mainLayout = layout;
            var header = Strip();
            var title = Caption("◈  Dataverse Logic Studio V5", 390);
            title.Font = new Font("Segoe UI", 16, FontStyle.Bold);
            title.Height = 40;
            header.Controls.AddRange(new Control[] { title, environment, Caption("Search columns", 110),
                search, ActionButton("Close", 82, () => CloseTool()) });
            Place(layout, header, 0, 0, 4);
            var ribbon = Strip();
            foreach (var name in "Home|JavaScript Studio|Web API & FetchXML|C# Plugin Studio|API & Execution|App Configuration|Solutions|Data Explorer|Tools|Utilities|Settings".Split('|'))
            {
                var item = ActionButton(name, name == "App Configuration" ? 140 : 101,
                    name == "App Configuration" ? new Action(ShowTables) : name == "Home" ? new Action(ShowHome) : null, name == "App Configuration");
                item.Height = 46;
                ribbon.Controls.Add(item);
            }
            Place(layout, ribbon, 0, 1, 4);
            var side = Strip(true);
            side.Controls.Add(Caption("◆  App Configuration", 170));
            var tabs = Strip();
            foreach (var name in "Tables|Columns|Relationships|Forms|Views|Charts|Dashboards|Sitemap|Model-Driven Apps|Security Roles|Publish".Split('|'))
            {
                Action go = null;
                if (name == "Tables") go = () => table.Focus();
                if (name == "Columns") go = ShowTables;
                if (name == "Forms") go = ShowFormPreview;
                if (name == "Sitemap") go = ShowSitemapPreview;
                side.Controls.Add(ActionButton(name, 162, go, name == "Tables"));
                tabs.Controls.Add(ActionButton(name, Math.Max(70, name.Length * 8 + 20), go, name == "Tables"));
            }
            side.Controls.Add(Caption("Quick Actions", 165));
            side.Controls.Add(ActionButton("Download Diyal icon", 162, DownloadDiyalIcon));
            side.Controls.Add(ActionButton("Open draft", 162, OpenDraft));
            side.Controls.Add(ActionButton("Sample project", 162, () => { if (ReplaceDraft()) Sample(); }));
            Place(layout, side, 0, 2, 1, 4);
            Place(layout, tabs, 1, 2, 3);
            var actions = Strip();
            table.Width = 165;
            actions.Controls.AddRange(new Control[] { Caption("Table", 45), table,
                ActionButton("Read Dataverse", 135, () => { if (ReplaceDraft()) ExecuteMethod(ReadTable); }),
                ActionButton("Save draft", 108, SaveDraft, true), ActionButton("Save & Publish", 126),
                ActionButton("+ New Column", 130, () => NewColumn(types[0]), true),
                ActionButton("Remove column", 135, RemoveColumn) });
            Place(layout, actions, 1, 3, 3);

            var palette = Strip(true);
            palette.Controls.Add(Caption("Add Column (Field Types)"));
            var filter = Input("");
            filter.AccessibleName = "Filter field types";
            palette.Controls.Add(filter);
            var tiles = Strip();
            tiles.Size = new Size(258, 520);
            tiles.Dock = DockStyle.None;
            tiles.WrapContents = true;
            tiles.Padding = System.Windows.Forms.Padding.Empty;
            int i = 0;
            foreach (var name in types)
            {
                var tile = ActionButton(name, 74, () => NewColumn(name));
                tile.Height = 60;
                tile.Font = new Font("Segoe UI", 8.5f);
                tile.ForeColor = new[] { Color.DeepSkyBlue, Color.Aquamarine, Color.Violet }[i++ % 3];
                tiles.Controls.Add(tile);
            }
            filter.TextChanged += (a, b) => {
                foreach (Control tile in tiles.Controls)
                    tile.Visible = tile.Text.IndexOf(filter.Text, StringComparison.OrdinalIgnoreCase) >= 0;
            };
            palette.Controls.Add(tiles);
            Place(layout, palette, 1, 4, 1, 2);
            ConfigureGrid();
            Place(layout, grid, 2, 4);
            var editor = Strip(true);
            editor.Controls.Add(Caption("Column Properties   /   General"));
            foreach (var box in new[] { type, required })
            {
                box.Width = 242;
                box.DropDownStyle = ComboBoxStyle.DropDownList;
                box.FlatStyle = FlatStyle.Flat;
                box.BackColor = PanelColor;
                box.ForeColor = Color.White;
            }
            type.Items.AddRange(types);
            required.Items.AddRange(new[] { "Optional", "Business Required", "Business Recommended", "System Required" });
            editor.Controls.AddRange(new Control[] { Caption("Display Name *"), display,
                Caption("Schema Name *"), schema, Caption("Data Type"), type, Caption("Required Level"), required });
            editor.Controls.AddRange(flags);
            editor.Controls.Add(ActionButton("Update draft column", 242, ApplyColumn, true));
            editor.Controls.Add(ActionButton("Cancel", 242, SelectColumn));
            Place(layout, editor, 3, 4, 1, 2);
            status.BackColor = Navy;
            status.Dock = DockStyle.Fill;
            Place(layout, status, 2, 5);
            Controls.Add(layout);
            Sample();
        }

        private static void Place(TableLayoutPanel layout, Control child, int x, int y, int w = 1, int h = 1)
        {
            child.Margin = new Padding(1);
            layout.Controls.Add(child, x, y);
            layout.SetColumnSpan(child, w);
            layout.SetRowSpan(child, h);
        }


        private void ShowTables()
        {
            if (workspace != null) { Controls.Remove(workspace); workspace.Dispose(); workspace = null; }
            mainLayout.Visible = true;
            grid.Focus();
        }

        private FlowLayoutPanel NewPreview(string title)
        {
            if (workspace != null) { Controls.Remove(workspace); workspace.Dispose(); }
            mainLayout.Visible = false;
            workspace = new Panel { Dock = DockStyle.Fill, BackColor = Navy, AutoScroll = true };
            var content = Strip(true);
            content.AutoScroll = true;
            content.Padding = new Padding(24);
            var heading = Caption(title, 900);
            heading.Font = new Font("Segoe UI", 19, FontStyle.Bold);
            heading.Height = 52;
            content.Controls.Add(heading);
            content.Controls.Add(ActionButton("← Tables and columns", 190, ShowTables, true));
            workspace.Controls.Add(content);
            Controls.Add(workspace);
            workspace.BringToFront();
            return content;
        }

        private void ShowHome()
        {
            var content = NewPreview("Dataverse Logic Studio V5");
            content.Controls.Add(Caption("Build  •  Configure  •  Integrate  •  Test  •  Deploy", 850));
            content.Controls.Add(Caption("Quick tools and screens", 500));
            var tools = new FlowLayoutPanel { Width = 980, Height = 180, WrapContents = true };
            tools.Controls.Add(ActionButton("Tables and columns", 220, ShowTables, true));
            tools.Controls.Add(ActionButton("Form designer preview", 220, ShowFormPreview));
            tools.Controls.Add(ActionButton("Sitemap designer preview", 220, ShowSitemapPreview));
            content.Controls.Add(tools);
            content.Controls.Add(Caption("Environment", 350));
            content.Controls.Add(Caption(environment.Text, 800));
        }

        private void ShowFormPreview()
        {
            var content = NewPreview("Forms & UI  /  Account – Main Form");
            content.Controls.Add(Caption("Design preview  •  Sample account fields", 900));
            content.Controls.Add(Caption("Account Information", 500));
            foreach (var field in new[] { "Account Name", "Account Number", "Account Type",
                "Industry", "Primary Contact", "Owner", "Email", "Phone",
                "Address 1", "City", "State / Province", "Country" })
            {
                var row = new FlowLayoutPanel { Width = 700, Height = 35 };
                row.Controls.Add(Caption(field, 170));
                row.Controls.Add(Input(""));
                content.Controls.Add(row);
            }
            content.Controls.Add(Caption("Preview only. Changes are not saved to Dataverse.", 700));
        }

        private void ShowSitemapPreview()
        {
            var content = NewPreview("Sitemap Designer  /  Sales App");
            content.Controls.Add(Caption("Design preview  •  Sample navigation", 800));
            var tree = new TreeView { Width = 550, Height = 400, BackColor = PanelColor,
                ForeColor = Color.White, BorderStyle = BorderStyle.FixedSingle };
            var root = tree.Nodes.Add("Sales App");
            var area = root.Nodes.Add("Sales Area");
            var customers = area.Nodes.Add("Customers");
            foreach (var name in new[] { "Accounts", "Contacts", "Leads" }) customers.Nodes.Add(name);
            var sales = area.Nodes.Add("Sales");
            foreach (var name in new[] { "Opportunities", "Quotes", "Orders", "Invoices" }) sales.Nodes.Add(name);
            area.Nodes.Add("Analytics").Nodes.Add("Sales Dashboard");
            area.Nodes.Add("External").Nodes.Add("Company Website");
            tree.ExpandAll();
            content.Controls.Add(tree);
            content.Controls.Add(Caption("Preview only. Changes are not saved to Dataverse.", 700));
        }

        private void ConfigureGrid()
        {
            grid.Dock = DockStyle.Fill;
            grid.BackgroundColor = Navy;
            grid.GridColor = Line;
            grid.RowHeadersVisible = false;
            grid.ReadOnly = true;
            grid.MultiSelect = false;
            grid.AllowUserToAddRows = grid.AllowUserToDeleteRows = false;
            grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.AllCells;
            grid.EnableHeadersVisualStyles = false;
            grid.ColumnHeadersHeight = 38;
            grid.RowTemplate.Height = 36;
            grid.ColumnHeadersDefaultCellStyle.BackColor = PanelColor;
            grid.ColumnHeadersDefaultCellStyle.ForeColor = Color.White;
            grid.DefaultCellStyle.BackColor = Navy;
            grid.DefaultCellStyle.ForeColor = Color.White;
            grid.DefaultCellStyle.SelectionBackColor = Blue;
            grid.AlternatingRowsDefaultCellStyle.BackColor = Color.FromArgb(14, 29, 48);
            grid.SelectionChanged += (s, e) => SelectColumn();
            search.TextChanged += (s, e) => FilterColumns();
        }

        private static DataTable Draft(string name)
        {
            var data = new DataTable("Columns");
            data.ExtendedProperties["Table"] = name;
            foreach (var field in new[] { "DisplayName", "SchemaName", "DataType", "RequiredLevel" })
                data.Columns.Add(field, typeof(string));
            foreach (var field in new[] { "Searchable", "Auditing", "Forms", "Views", "QuickCreate" })
                data.Columns.Add(field, typeof(bool));
            return data;
        }

        private void Bind(DataTable data)
        {
            grid.DataSource = null;
            columns = data;
            table.Text = Convert.ToString(data.ExtendedProperties["Table"]);
            search.Clear();
            grid.DataSource = data.DefaultView;
            var headers = new[] { "Display Name", "Schema Name", "Data Type", "Required", "Searchable" };
            foreach (DataGridViewColumn column in grid.Columns)
            {
                column.Visible = column.Index < headers.Length;
                if (column.Visible) column.HeaderText = headers[column.Index];
            }
            FilterColumns();
            SelectColumn();
        }

        private void FilterColumns()
        {
            var pattern = string.Concat(search.Text.Select(c => c == '\'' ? "''" :
                "[]*%".Contains(c) ? "[" + c + "]" : c.ToString()));
            columns.DefaultView.RowFilter = pattern.Length == 0 ? "" :
                "DisplayName LIKE '%" + pattern + "%' OR SchemaName LIKE '%" + pattern + "%'";
            status.Text = "   Columns  (" + columns.DefaultView.Count + " of " + columns.Rows.Count +
                ")     •     Local draft only";
        }

        private void Sample()
        {
            var data = Draft("rhc_project");
            string[] names = "Project Number|Project Name|Engineering Ref. No.|Customer|Sector (End User)|Project Type|Project Group|Region|PO Date|PO Value|Start Date|End Date".Split('|');
            string[] keys = "projectnumber projectname engineeringrefno customer enduser projecttype projectgroup region podate povalue startdate enddate".Split(' ');
            int[] kinds = { 0, 0, 0, 5, 5, 2, 2, 2, 8, 13, 8, 8 };
            for (int i = 0; i < names.Length; i++)
                data.Rows.Add(names[i], "rhc_" + keys[i], types[kinds[i]],
                    new[] { 0, 1, 3, 5, 8 }.Contains(i) ? "Business Required" : "Optional",
                    true, true, true, true, false);
            Bind(data);
            grid.CurrentCell = grid.Rows[5].Cells[0];
            SelectColumn();
        }

        private void SelectColumn()
        {
            var selected = grid.SelectedRows.Count == 0 ? null : grid.SelectedRows[0].DataBoundItem as DataRowView;
            if (selected == null || selected.Row.RowState == DataRowState.Detached)
            {
                ResetEditor(types[0]);
                return;
            }
            editing = selected.Row;
            display.Text = (string)editing[0];
            schema.Text = (string)editing[1];
            if (!type.Items.Contains(editing[2])) type.Items.Add(editing[2]);
            type.SelectedItem = editing[2];
            required.SelectedItem = editing[3];
            for (int i = 0; i < flags.Length; i++) flags[i].Checked = (bool)editing[i + 4];
        }

        private void ResetEditor(string kind)
        {
            editing = null;
            display.Clear();
            schema.Clear();
            type.SelectedItem = kind;
            required.SelectedIndex = 0;
            for (int i = 0; i < flags.Length; i++) flags[i].Checked = i == 0;
        }

        private void NewColumn(string kind)
        {
            ResetEditor(kind);
            display.Focus();
        }

        private void ApplyColumn()
        {
            var key = schema.Text.Trim();
            if (key.Length == 0 || display.Text.Trim().Length == 0 || required.SelectedIndex < 0 ||
                columns.Rows.Cast<DataRow>().Any(r => r != editing &&
                    string.Equals((string)r[1], key, StringComparison.OrdinalIgnoreCase)))
            {
                MessageBox.Show("Enter a display name, a unique schema name and a required level.");
                return;
            }
            var row = editing ?? columns.NewRow();
            row.ItemArray = new object[] { display.Text.Trim(), key, type.Text, required.Text,
                flags[0].Checked, flags[1].Checked, flags[2].Checked, flags[3].Checked, flags[4].Checked };
            if (row.RowState == DataRowState.Detached) columns.Rows.Add(row);
            search.Clear();
            FilterColumns();
            foreach (DataGridViewRow item in grid.Rows)
                if (((DataRowView)item.DataBoundItem).Row == row)
                {
                    grid.CurrentCell = item.Cells[0];
                    break;
                }
            SelectColumn();
        }

        private void RemoveColumn()
        {
            if (editing == null || MessageBox.Show("Remove " + editing[0] + " from the draft?",
                "Remove column", MessageBoxButtons.YesNo) != DialogResult.Yes) return;
            columns.Rows.Remove(editing);
            FilterColumns();
            SelectColumn();
        }

        private bool ReplaceDraft()
        {
            return MessageBox.Show("Replace the current local draft? Unsaved changes will be lost.",
                "Replace draft", MessageBoxButtons.YesNo) == DialogResult.Yes;
        }

        private void DownloadDiyalIcon()
        {
            using (var dialog = new SaveFileDialog { FileName = "Diyal.png", Filter = "PNG image (*.png)|*.png" })
            {
                if (dialog.ShowDialog(this) != DialogResult.OK) return;
                try
                {
                    File.WriteAllBytes(dialog.FileName, Convert.FromBase64String(DiyalIcons.Big));
                }
                catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
                {
                    MessageBox.Show(this, ex.Message, "Cannot save icon", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
        }

        private void SaveDraft()
        {
            using (var dialog = new SaveFileDialog { Filter = "Studio draft (*.xml)|*.xml" })
            {
                if (dialog.ShowDialog() != DialogResult.OK) return;
                try
                {
                    columns.ExtendedProperties["Table"] = table.Text.Trim();
                    new XElement("StudioDraft", new XAttribute("table", table.Text.Trim()),
                        columns.Rows.Cast<DataRow>().Select(row => new XElement("Column",
                            columns.Columns.Cast<DataColumn>().Select(c =>
                                new XAttribute(c.ColumnName, row[c]))))).Save(dialog.FileName);
                }
                catch (Exception ex) { MessageBox.Show(ex.Message, "Save draft"); }
            }
        }

        private void OpenDraft()
        {
            using (var dialog = new OpenFileDialog { Filter = "Studio draft (*.xml)|*.xml" })
            {
                if (dialog.ShowDialog() != DialogResult.OK || !ReplaceDraft()) return;
                try
                {
                    XElement root;
                    using (var reader = System.Xml.XmlReader.Create(dialog.FileName,
                        new System.Xml.XmlReaderSettings { XmlResolver = null, MaxCharactersInDocument = 10000000 }))
                        root = XElement.Load(reader);
                    if (root.Name != "StudioDraft" || root.Attribute("table") == null)
                        throw new FormatException("Invalid Studio draft.");
                    var data = Draft((string)root.Attribute("table"));
                    foreach (var item in root.Elements("Column"))
                    {
                        var row = data.NewRow();
                        foreach (DataColumn field in data.Columns)
                        {
                            var attr = item.Attribute(field.ColumnName);
                            if (attr == null) throw new FormatException("Missing " + field.ColumnName);
                            row[field] = field.DataType == typeof(bool) ? (object)(bool)attr : attr.Value;
                        }
                        if (!required.Items.Contains(row[3])) throw new FormatException("Invalid required level.");
                        data.Rows.Add(row);
                    }
                    Bind(data);
                }
                catch (Exception ex) { MessageBox.Show(ex.Message, "Open draft"); }
            }
        }

        private void ReadTable()
        {
            var name = table.Text.Trim();
            if (name.Length == 0) { MessageBox.Show("Enter a table logical name."); return; }
            var service = Service;
            var version = connectionVersion;
            WorkAsync(new WorkAsyncInfo
            {
                Message = "Reading column metadata",
                Work = (worker, args) =>
                {
                    var response = (RetrieveEntityResponse)service.Execute(new RetrieveEntityRequest
                    {
                        LogicalName = name, EntityFilters = EntityFilters.Attributes
                    });
                    var data = Draft(name);
                    foreach (var field in response.EntityMetadata.Attributes.OrderBy(a => a.LogicalName))
                    {
                        var level = field.RequiredLevel?.Value;
                        data.Rows.Add(field.DisplayName?.UserLocalizedLabel?.Label ?? field.LogicalName,
                            field.SchemaName ?? field.LogicalName, field.AttributeType?.ToString() ?? "Unknown",
                            level == AttributeRequiredLevel.SystemRequired ? "System Required" :
                            level == AttributeRequiredLevel.ApplicationRequired ? "Business Required" :
                            level == AttributeRequiredLevel.Recommended ? "Business Recommended" : "Optional",
                            field.IsValidForAdvancedFind?.Value == true, field.IsAuditEnabled?.Value == true,
                            field.IsValidForForm == true, field.IsValidForGrid == true, false);
                    }
                    args.Result = data;
                },
                PostWorkCallBack = args =>
                {
                    if (IsDisposed || version != connectionVersion) return;
                    if (args.Error != null) MessageBox.Show(args.Error.Message, "Read Dataverse");
                    else Bind((DataTable)args.Result);
                }
            });
        }

        public override void UpdateConnection(IOrganizationService newService, ConnectionDetail detail,
            string actionName, object parameter)
        {
            base.UpdateConnection(newService, detail, actionName, parameter);
            connectionVersion++;
            environment.Text = "Environment  ·  " + (detail?.WebApplicationUrl ?? "Offline");
        }

        private void tsbClose_Click(object sender, EventArgs e) { CloseTool(); }
        private void tsbSample_Click(object sender, EventArgs e) { Sample(); }
    }
}
