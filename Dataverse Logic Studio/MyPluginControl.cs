using McTools.Xrm.Connection;
using Microsoft.Xrm.Sdk;
using Microsoft.Xrm.Sdk.Messages;
using Microsoft.Xrm.Sdk.Query;
using System.Collections.Generic;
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
        private static readonly Color Surface = Color.White;
        private static readonly Color Ink = Color.FromArgb(20, 37, 57);
        private static readonly Color PanelColor = Color.FromArgb(244, 248, 253);
        private static readonly Color Blue = Color.FromArgb(208, 234, 255);
        private static readonly Color Line = Color.FromArgb(176, 194, 211);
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
        private readonly ComboBox solutions = Picker("Solution", 260);
        private readonly ComboBox tables = Picker("Table", 300);
        private readonly Label hint = Caption("Choose Load solutions to connect, or enter a logical name.", 510);
        private int catalogVersion;

        private static ComboBox Picker(string name, int width)
        {
            return new ComboBox { AccessibleName = name, Width = width, DropDownWidth = 490,
                DropDownStyle = ComboBoxStyle.DropDownList, BackColor = Surface, ForeColor = Ink,
                MaxDropDownItems = 16, AutoCompleteMode = AutoCompleteMode.SuggestAppend,
                AutoCompleteSource = AutoCompleteSource.ListItems };
        }

        public MyPluginControl()
        {
            InitializeComponent();
            toolStripMenu.Hide();
            Name = "DataverseLogicStudio";
        }

        private static TextBox Input(string value)
        {
            return new TextBox { Text = value, Width = 242, BackColor = PanelColor,
                ForeColor = Ink, BorderStyle = BorderStyle.FixedSingle };
        }

        private static Label Caption(string title, int width = 245)
        {
            return new Label { Text = title, Width = width, Height = 27, AutoEllipsis = true,
                TextAlign = ContentAlignment.MiddleLeft, ForeColor = Ink };
        }

        private static CheckBox Flag(string title)
        {
            return new CheckBox { Text = title, Width = 242, Height = 25,
                CheckAlign = ContentAlignment.MiddleRight, ForeColor = Ink };
        }

        private static Button ActionButton(string title, int width, Action click = null, bool active = false)
        {
            var button = new Button { Text = title, Width = width, Height = 34,
                BackColor = active ? Blue : PanelColor, ForeColor = Ink,
                FlatStyle = FlatStyle.Flat, UseVisualStyleBackColor = false };
            button.FlatAppearance.BorderColor = active ? Color.DeepSkyBlue : Line;
            button.Enabled = click != null;
            if (click != null) button.Click += (s, e) => click();
            return button;
        }

        private static FlowLayoutPanel Strip(bool vertical = false)
        {
            return new FlowLayoutPanel { Dock = DockStyle.Fill, BackColor = Surface,
                FlowDirection = vertical ? FlowDirection.TopDown : FlowDirection.LeftToRight,
                WrapContents = false, AutoScroll = true, Padding = new Padding(4) };
        }

        private void MyPluginControl_Load(object sender, EventArgs e)
        {
            Load -= MyPluginControl_Load;
            AutoScroll = true;
            BackColor = Line;
            ForeColor = Ink;
            Font = new Font("Segoe UI", 10);
            var layout = new TableLayoutPanel { ColumnCount = 3, RowCount = 6, Dock = DockStyle.Fill,
                MinimumSize = new Size(900, 560), BackColor = Line, ForeColor = Ink };
            foreach (int width in new[] { 285, 0, 282 })
                layout.ColumnStyles.Add(width == 0 ? new ColumnStyle(SizeType.Percent, 100) :
                    new ColumnStyle(SizeType.Absolute, width));
            foreach (int height in new[] { 54, 54, 54, 54, 0, 40 })
                layout.RowStyles.Add(height == 0 ? new RowStyle(SizeType.Percent, 100) :
                    new RowStyle(SizeType.Absolute, height));

            mainLayout = layout;
            var header = Strip();
            var title = Caption("Dataverse Logic Studio", 252);
            title.Font = new Font("Segoe UI", 14, FontStyle.Bold);
            title.Height = 36;
            header.Controls.AddRange(new Control[] { title, ActionButton("Home", 76, ShowHome),
                ActionButton("Forms preview", 130, ShowFormPreview),
                ActionButton("Sitemap preview", 145, ShowSitemapPreview), environment,
                ActionButton("Close", 74, () => CloseTool()) });
            Place(layout, header, 0, 0, 3);

            var ribbon = Strip();
            hint.Width = 310;
            ribbon.Controls.AddRange(new Control[] {
                ActionButton("Load solutions", 138, () => ExecuteMethod(LoadSolutions), true),
                Caption("Solution", 75), solutions, ActionButton("Load tables", 120,
                    () => ExecuteMethod(LoadTables), true), hint });
            Place(layout, ribbon, 0, 1, 3);
            solutions.SelectedIndexChanged += (sender2, args) => {
                catalogVersion++;
                tables.Items.Clear();
                logical.Clear();
                if (solutions.SelectedIndex >= 0) hint.Text = "Click Load tables for this solution.";
            };
            tables.SelectedIndexChanged += (sender2, args) => {
                var selected = tables.SelectedItem as Choice;
                if (selected != null) logical.Text = selected.Name;
            };
            var lookup = Strip();
            logical.Width = 184;
            lookup.Controls.AddRange(new Control[] { Caption("Table", 52), tables,
                Caption("Logical name", 106), logical,
                ActionButton("Load columns", 135, () => ExecuteMethod(ReadTable), true) });
            Place(layout, lookup, 0, 2, 3);

            var actions = Strip();
            table.Width = 165;
            search.Width = 160;
            actions.Controls.AddRange(new Control[] { Caption("Draft", 48), table,
                ActionButton("Save draft", 103, SaveDraft), ActionButton("Open draft", 108, OpenDraft),
                Caption("Search columns", 120), search, ActionButton("Remove column", 145, RemoveColumn),
                ActionButton("Sample project", 135, () => { if (ReplaceDraft()) Sample(); }),
                ActionButton("Download Diyal icon", 175, DownloadDiyalIcon) });
            Place(layout, actions, 0, 3, 3);

            var palette = Strip(true);
            palette.Controls.Add(ActionButton("+ New column", 242, () => NewColumn(types[0]), true));
            palette.Controls.Add(Caption("Add Column (Field Types)"));
            palette.Controls.Add(Caption("Filter field types"));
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
                tile.ForeColor = new[] { Color.DarkBlue, Color.DarkGreen, Color.Indigo }[i++ % 3];
                tiles.Controls.Add(tile);
            }
            filter.TextChanged += (a, b) => {
                foreach (Control tile in tiles.Controls)
                    tile.Visible = tile.Text.IndexOf(filter.Text, StringComparison.OrdinalIgnoreCase) >= 0;
            };
            palette.Controls.Add(tiles);
            Place(layout, palette, 0, 4, 1, 2);
            ConfigureGrid();
            Place(layout, grid, 1, 4);
            var editor = Strip(true);
            editor.Controls.Add(Caption("Column Properties   /   General"));
            foreach (var box in new[] { type, required })
            {
                box.Width = 242;
                box.DropDownStyle = ComboBoxStyle.DropDownList;
                box.FlatStyle = FlatStyle.Flat;
                box.BackColor = PanelColor;
                box.ForeColor = Ink;
            }
            type.Items.AddRange(types);
            required.Items.AddRange(new[] { "Optional", "Business Required", "Business Recommended", "System Required" });
            editor.Controls.AddRange(new Control[] { Caption("Display Name *"), display,
                Caption("Schema Name *"), schema, Caption("Data Type"), type, Caption("Required Level"), required });
            editor.Controls.AddRange(flags);
            editor.Controls.Add(ActionButton("Update draft column", 242, ApplyColumn, true));
            editor.Controls.Add(ActionButton("Cancel", 242, SelectColumn));
            Place(layout, editor, 2, 4, 1, 2);
            status.BackColor = Surface;
            status.Dock = DockStyle.Fill;
            Place(layout, status, 1, 5);
            Controls.Add(layout);
            Sample();
            if (Service != null) BeginInvoke(new Action(() => {
                if (!IsDisposed && Service != null && solutions.Items.Count == 0) LoadSolutions();
            }));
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
            workspace = new Panel { Dock = DockStyle.Fill, BackColor = Surface, AutoScroll = true };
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
                ForeColor = Ink, BorderStyle = BorderStyle.FixedSingle };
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
            grid.BackgroundColor = Surface;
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
            grid.ColumnHeadersDefaultCellStyle.ForeColor = Ink;
            grid.DefaultCellStyle.BackColor = Surface;
            grid.DefaultCellStyle.ForeColor = Ink;
            grid.DefaultCellStyle.SelectionBackColor = Blue;
            grid.DefaultCellStyle.SelectionForeColor = Ink;
            grid.ColumnHeadersDefaultCellStyle.SelectionBackColor = PanelColor;
            grid.ColumnHeadersDefaultCellStyle.SelectionForeColor = Ink;
            grid.AlternatingRowsDefaultCellStyle.BackColor = Color.FromArgb(246, 249, 253);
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
            if (grid.Rows.Count > 5) grid.CurrentCell = grid.Rows[5].Cells[0];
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

        private readonly TextBox logical = Input("");

        private sealed class Choice
        {
            public Guid Id;
            public string Name;
            public string Title;
            public override string ToString() { return Title; }
        }

        private static IEnumerable<Entity> Pages(IOrganizationService service, QueryExpression query)
        {
            query.PageInfo = new PagingInfo { Count = 5000, PageNumber = 1 };
            while (true)
            {
                var page = service.RetrieveMultiple(query);
                foreach (var row in page.Entities) yield return row;
                if (!page.MoreRecords) yield break;
                query.PageInfo.PageNumber++;
                query.PageInfo.PagingCookie = page.PagingCookie;
            }
        }

        private void LoadSolutions()
        {
            if (Service == null) return;
            solutions.Items.Clear();
            tables.Items.Clear();
            logical.Clear();
            var service = Service;
            var request = ++catalogVersion;
            hint.Text = "Reading solutions…";
            WorkAsync(new WorkAsyncInfo
            {
                Message = "Reading Dataverse solutions",
                Work = (worker, args) =>
                {
                    var query = new QueryExpression("solution")
                    {
                        ColumnSet = new ColumnSet("friendlyname", "uniquename")
                    };
                    query.AddOrder("friendlyname", OrderType.Ascending);
                    query.AddOrder("solutionid", OrderType.Ascending);
                    args.Result = Pages(service, query).Select(row => new Choice {
                        Id = row.Id, Name = row.GetAttributeValue<string>("uniquename"),
                        Title = row.GetAttributeValue<string>("friendlyname") + " (" +
                            row.GetAttributeValue<string>("uniquename") + ")"
                    }).ToArray();
                },
                PostWorkCallBack = args =>
                {
                    if (IsDisposed || request != catalogVersion) return;
                    solutions.Items.Add(new Choice { Title = "All tables in environment" });
                    if (args.Error == null) solutions.Items.AddRange((Choice[])args.Result);
                    solutions.SelectedIndex = 0;
                    if (args.Error != null)
                    {
                        hint.Text = "Solutions unavailable. Try Load tables.";
                        MessageBox.Show(args.Error.Message, "Read solutions");
                    }
                }
            });
        }

        private void LoadTables()
        {
            if (Service == null) return;
            var selected = solutions.SelectedItem as Choice;
            if (selected == null)
            {
                LoadSolutions();
                return;
            }
            var service = Service;
            var request = ++catalogVersion;
            tables.Items.Clear();
            logical.Clear();
            hint.Text = "Reading table names…";
            WorkAsync(new WorkAsyncInfo
            {
                Message = "Loading tables for " + selected.Title,
                Work = (worker, args) =>
                {
                    HashSet<Guid> ids = null;
                    if (selected.Id != Guid.Empty)
                    {
                        var query = new QueryExpression("solutioncomponent") { ColumnSet = new ColumnSet("objectid") };
                        query.Criteria.AddCondition("solutionid", ConditionOperator.Equal, selected.Id);
                        query.Criteria.AddCondition("componenttype", ConditionOperator.Equal, 1);
                        query.AddOrder("solutioncomponentid", OrderType.Ascending);
                        ids = new HashSet<Guid>(Pages(service, query).Select(row => row.GetAttributeValue<Guid>("objectid")));
                        if (ids.Count == 0) { args.Result = new Choice[0]; return; }
                    }
                    var response = (RetrieveAllEntitiesResponse)service.Execute(
                        new RetrieveAllEntitiesRequest { EntityFilters = EntityFilters.Entity, RetrieveAsIfPublished = false });
                    args.Result = response.EntityMetadata
                        .Where(t => ids == null || (t.MetadataId.HasValue && ids.Contains(t.MetadataId.Value)))
                        .Select(t => new Choice { Name = t.LogicalName,
                            Title = (t.DisplayName?.UserLocalizedLabel?.Label ?? t.SchemaName ?? t.LogicalName)
                                + " (" + t.LogicalName + ")" })
                        .OrderBy(t => t.Title, StringComparer.CurrentCultureIgnoreCase).ToArray();
                },
                PostWorkCallBack = args =>
                {
                    if (IsDisposed || request != catalogVersion) return;
                    if (args.Error != null)
                    {
                        hint.Text = "Could not read tables. Enter a logical name below.";
                        MessageBox.Show(args.Error.Message, "Read tables");
                        return;
                    }
                    var items = (Choice[])args.Result;
                    tables.BeginUpdate();
                    try { tables.Items.AddRange(items); }
                    finally { tables.EndUpdate(); }
                    if (items.Length > 0) tables.SelectedIndex = 0;
                    hint.Text = items.Length == 0 ? "No published tables found." :
                        items.Length + " tables. Choose one and click Load columns.";
                }
            });
        }

        private void ReadTable()
        {
            var name = logical.Text.Trim();
            if (name.Length == 0) { MessageBox.Show("Enter a table logical name."); return; }
            if (Service == null || !ReplaceDraft()) return;
            var service = Service;
            var version = connectionVersion;
            var request = ++catalogVersion;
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
                    if (IsDisposed || version != connectionVersion || request != catalogVersion) return;
                    if (args.Error != null) MessageBox.Show(args.Error.Message, "Read Dataverse");
                    else Bind((DataTable)args.Result);
                }
            });
        }

        public override void UpdateConnection(IOrganizationService newService, ConnectionDetail detail,
            string actionName, object parameter)
        {
            bool hadService = Service != null;
            base.UpdateConnection(newService, detail, actionName, parameter);
            connectionVersion++;
            catalogVersion++;
            solutions.Items.Clear();
            tables.Items.Clear();
            if (hadService) logical.Clear();
            hint.Text = "Choose Load solutions to refresh the list.";
            environment.Text = "Environment  ·  " + (detail?.WebApplicationUrl ?? "Offline");
        }

        private void tsbClose_Click(object sender, EventArgs e) { CloseTool(); }
        private void tsbSample_Click(object sender, EventArgs e) { Sample(); }
    }
}
