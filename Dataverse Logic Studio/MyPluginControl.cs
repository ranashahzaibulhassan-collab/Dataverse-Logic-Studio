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

        private int connectionVersion;
        private readonly ComboBox solutions = Picker("Solution", 260);
        private readonly ComboBox tables = Picker("Table", 300);
        private readonly Label hint = Caption("Choose Load solutions to connect, or enter a logical name.", 510);
        private int catalogVersion;

        private static ComboBox Picker(string name, int width)
        {
            return new ComboBox { AccessibleName = name, Width = width, DropDownWidth = 490,
                DropDownStyle = ComboBoxStyle.DropDownList, BackColor = Surface, ForeColor = Ink,
                MaxDropDownItems = 16,
                // WinForms validates DropDownList against the current source when setting the mode.
                AutoCompleteSource = AutoCompleteSource.ListItems,
                AutoCompleteMode = AutoCompleteMode.SuggestAppend };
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
            return new Label { Text = title, UseMnemonic = false, Width = width, Height = 27, AutoEllipsis = true,
                TextAlign = ContentAlignment.MiddleLeft, ForeColor = Ink };
        }

        private static CheckBox Flag(string title)
        {
            return new CheckBox { Text = title, Width = 242, Height = 25,
                CheckAlign = ContentAlignment.MiddleRight, ForeColor = Ink };
        }

        private static Button ActionButton(string title, int width, Action click = null, bool active = false)
        {
            var button = new Button { Text = title, UseMnemonic = false, Width = width, Height = 34,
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
            foreach (int height in new[] { -1, 68, 68, 68, 0, 40 })
                layout.RowStyles.Add(height == 0 ? new RowStyle(SizeType.Percent, 100) :
                    new RowStyle(SizeType.Absolute, Math.Max(0, height)));

            mainLayout = layout;
            var header = Strip();
            var title = Caption("Dataverse Logic Studio  1.3.1", 315);
            title.Font = new Font("Segoe UI", 14, FontStyle.Bold);
            title.Height = 36;
            pages.Items.AddRange(routes);
            environment.Width = 238;
            header.Height = 66;
            header.Dock = DockStyle.Top;
            previousScreen = ActionButton("Previous", 100, () => MoveScreen(-1));
            nextScreen = ActionButton("Next", 82, () => MoveScreen(1), true);
            header.Controls.AddRange(new Control[] { title, ActionButton("Home", 78, () => Navigate("Home")),
                previousScreen, pages, nextScreen, position, environment,
                ActionButton("Close", 78, () => CloseTool()) });
            Controls.Add(body);
            Controls.Add(header);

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
            tiles.Size = new Size(248, 940);
            tiles.Dock = DockStyle.None;
            tiles.WrapContents = true;
            tiles.Padding = System.Windows.Forms.Padding.Empty;
            foreach (var name in types)
            {
                var tile = ActionButton(name, 112, () => NewColumn(name));
                tile.Height = 52;
                tile.Font = Font;
                tile.ForeColor = Ink;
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
            body.Controls.Add(layout);
            pages.SelectedIndexChanged += (o, args) => { if (pages.SelectedIndex >= 0) Navigate(pages.Text); };
            pages.SelectedItem = "Tables & columns";
            Navigate("Home");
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


        private readonly ComboBox pages = Picker("Screen", 228);
        private readonly Panel body = new Panel { Dock = DockStyle.Fill, BackColor = Surface, AutoScroll = true };
        private readonly Dictionary<string, Control> screens = new Dictionary<string, Control>();
        private sealed class Section
        {
            public readonly string Title;
            public readonly string[] Items;
            public Section(string title, params string[] items) { Title = title; Items = items; }
        }

        // One source of truth for the dashboard, screen picker and sequential navigation.
        private static readonly Section[] sections = {
            new Section("01   Select data", "Solutions", "Tables & columns", "Relationships"),
            new Section("02   Design", "Forms", "Views", "Charts", "Dashboards"),
            new Section("03   Configure apps", "Sitemap", "Model-driven apps", "Security roles"),
            new Section("04   Develop", "JavaScript Studio", "C# Plugin Studio", "Web API & FetchXML"),
            new Section("05   Test", "API Execution", "Data Explorer"),
            new Section("06   Release", "Publish"),
            new Section("Workspace", "Tools", "Utilities", "Settings")
        };
        private static readonly string[] routes = new[] { "Home" }.Concat(sections.SelectMany(s => s.Items)).ToArray();
        private readonly Label position = Caption("", 195);
        private Action openSelectedSolution;
        private Button previousScreen;
        private Button nextScreen;

        private void MoveScreen(int direction)
        {
            if (direction == 1 && pages.Text == "Solutions" && openSelectedSolution != null)
            {
                openSelectedSolution();
                return;
            }
            int index = pages.SelectedIndex + direction;
            if (index >= 0 && index < routes.Length) Navigate(routes[index]);
        }

        private void Navigate(string name)
        {
            if (pages.Text != name) { pages.SelectedItem = name; return; }
            int index = Array.IndexOf(routes, name);
            previousScreen.Enabled = index > 0;
            nextScreen.Enabled = index < routes.Length - 1;
            nextScreen.Text = index == 0 ? "Start" : "Next";
            position.Text = index == 0 ? "Home" : sections.First(g => g.Items.Contains(name)).Title;
            Control next;
            if (!screens.TryGetValue(name, out next))
            {
                switch (name)
                {
                    case "Home": next = HomeScreen(); break;
                    case "Tables & columns": next = mainLayout; break;
                    case "JavaScript Studio": case "C# Plugin Studio": case "Web API & FetchXML":
                    case "API Execution": case "Data Explorer": next = EditorScreen(name); break;
                    case "Settings": case "Tools": case "Utilities": case "Publish": next = Options(name); break;
                    default: next = Browser(name); break;
                }
                screens[name] = next;
                if (next.Parent == null) body.Controls.Add(next);
            }
            foreach (Control c in body.Controls) c.Visible = c == next;
            next.BringToFront();
            body.AutoScrollPosition = Point.Empty;
        }

        private Control HomeScreen()
        {
            var home = Strip(true);
            home.Padding = new Padding(20, 12, 20, 12);
            var intro = Caption("Dataverse workspace", 570);
            intro.Font = new Font("Segoe UI", 18, FontStyle.Bold);
            intro.Height = 44;
            home.Controls.Add(intro);
            home.Controls.Add(Caption("Start with Solutions to choose a table, or open any screen below.", 690));
            foreach (var section in sections)
            {
                var row = Strip();
                row.Dock = DockStyle.None;
                row.Padding = new Padding(6);
                row.BackColor = section.Title == "Workspace" ? PanelColor : Color.FromArgb(237,246,255);
                row.WrapContents = true;
                row.AutoScroll = false;
                var group = Caption(section.Title, 200);
                group.Font = new Font("Segoe UI", 10, FontStyle.Bold);
                group.ForeColor = Color.FromArgb(22, 69, 120);
                group.Height = 46;
                row.Controls.Add(group);
                foreach (var item in section.Items)
                {
                    var button = ActionButton(item, 192, () => Navigate(item), item == "Solutions");
                    button.Height = 46;
                    row.Controls.Add(button);
                }
                home.Controls.Add(row);
            }
            Action fit = () => {
                int width = Math.Max(440, Math.Min(home.ClientSize.Width - 74, 1080));
                foreach (var row in home.Controls.OfType<FlowLayoutPanel>())
                {
                    row.Width = width;
                    int perLine = Math.Max(1, (width - 20) / 206);
                    row.Height = 14 + 52 * ((row.Controls.Count + perLine - 1) / perLine);
                }
            };
            home.Resize += (o, e) => fit();
            fit();
            return home;
        }

        private static TableLayoutPanel Page(string name, out FlowLayoutPanel bar)
        {
            var page = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2,
                BackColor = Surface, ForeColor = Ink, Padding = new Padding(8) };
            page.RowStyles.Add(new RowStyle(SizeType.Absolute, 74));
            page.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            bar = Strip();
            var heading = Caption(name, Math.Max(110, name.Length * 11 + 16));
            heading.Font = new Font("Segoe UI", 11, FontStyle.Bold);
            heading.Height = 34;
            bar.Controls.Add(heading);
            page.Controls.Add(bar, 0, 0);
            return page;
        }

        private static TextBox Document(string value)
        {
            var text = Input("");
            text.Multiline = true;
            text.WordWrap = false;
            text.ScrollBars = ScrollBars.Both;
            text.AcceptsTab = true;
            text.Dock = DockStyle.Fill;
            text.Font = new Font("Consolas", 11);
            text.BackColor = Surface;
            text.Text = value;
            return text;
        }

        private static DataGridView ListGrid()
        {
            var view = new DataGridView { Dock = DockStyle.Fill, BackgroundColor = Surface, GridColor = Line,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill, RowHeadersVisible = false,
                MultiSelect = false, ReadOnly = true, AllowUserToAddRows = false, AllowUserToDeleteRows = false,
                EnableHeadersVisualStyles = false, SelectionMode = DataGridViewSelectionMode.FullRowSelect };
            view.DefaultCellStyle.BackColor = Surface;
            view.DefaultCellStyle.ForeColor = Ink;
            view.DefaultCellStyle.SelectionBackColor = Blue;
            view.DefaultCellStyle.SelectionForeColor = Ink;
            view.ColumnHeadersDefaultCellStyle.BackColor = PanelColor;
            view.ColumnHeadersDefaultCellStyle.ForeColor = Ink;
            view.ColumnHeadersDefaultCellStyle.SelectionBackColor = Blue;
            view.ColumnHeadersDefaultCellStyle.SelectionForeColor = Ink;
            view.ColumnAdded += (o, args) => args.Column.MinimumWidth = 145;
            view.RowTemplate.Height = 32;
            return view;
        }

        private void Request(Control owner, string message, Func<IOrganizationService,object> work, Action<object> done)
        {
            if (Service == null) { MessageBox.Show("Connect to Dataverse in XrmToolBox, then try again."); return; }
            var version = connectionVersion;
            var service = Service;
            WorkAsync(new WorkAsyncInfo {
                Message = message, Work = (w, a) => a.Result = work(service),
                PostWorkCallBack = a => {
                    if (IsDisposed || owner.IsDisposed || version != connectionVersion || a.Cancelled) return;
                    if (a.Error != null) { MessageBox.Show(a.Error.Message, message); return; }
                    try { done(a.Result); } catch (Exception ex) { MessageBox.Show(ex.Message, message); }
                }
            });
        }

        private static void SaveText(string filename, string value)
        {
            using (var dialog = new SaveFileDialog { FileName = filename, Filter = "All files|*.*" })
                if (dialog.ShowDialog() == DialogResult.OK)
                    try { File.WriteAllText(dialog.FileName, value); }
                    catch (Exception ex) { MessageBox.Show(ex.Message); }
        }

        private static void OpenText(TextBox text)
        {
            using (var dialog = new OpenFileDialog())
                if (dialog.ShowDialog() == DialogResult.OK)
                    try { text.Text = File.ReadAllText(dialog.FileName); }
                    catch (Exception ex) { MessageBox.Show(ex.Message); }
        }

        private static string Cell(Entity row, string key)
        {
            if (row.FormattedValues.Contains(key)) return row.FormattedValues[key];
            object value;
            if (!row.Attributes.TryGetValue(key, out value)) return "";
            if (value is AliasedValue) value = ((AliasedValue)value).Value;
            if (value is EntityReference) return ((EntityReference)value).Name ?? ((EntityReference)value).Id.ToString();
            if (value is Money) return ((Money)value).Value.ToString();
            if (value is OptionSetValue) return ((OptionSetValue)value).Value.ToString();
            return Convert.ToString(value);
        }

        private static DataTable Records(IEnumerable<Entity> rows)
        {
            var list = rows.ToList();
            var data = new DataTable();
            var fields = list.SelectMany(x => x.Attributes.Keys).Distinct().OrderBy(x => x).ToArray();
            foreach (var field in fields) data.Columns.Add(field);
            foreach (var row in list) data.Rows.Add(fields.Select(k => Cell(row, k)).ToArray());
            return data;
        }

        private static DataTable Browse(IOrganizationService service, string screen, string entity)
        {
            if (screen == "Relationships")
            {
                var result = (RetrieveEntityResponse)service.Execute(new RetrieveEntityRequest {
                    LogicalName = entity, EntityFilters = EntityFilters.Relationships });
                var meta = result.EntityMetadata;
                var data = new DataTable();
                foreach (var field in new[] { "Relationship", "Type", "From", "To" }) data.Columns.Add(field);
                foreach (var r in meta.OneToManyRelationships) data.Rows.Add(r.SchemaName, "1:N", r.ReferencedEntity, r.ReferencingEntity);
                foreach (var r in meta.ManyToOneRelationships) data.Rows.Add(r.SchemaName, "N:1", r.ReferencingEntity, r.ReferencedEntity);
                foreach (var r in meta.ManyToManyRelationships) data.Rows.Add(r.SchemaName, "N:N", r.Entity1LogicalName, r.Entity2LogicalName);
                return data;
            }
            string spec;
            switch (screen)
            {
                case "Solutions": spec = "solution friendlyname uniquename version ismanaged"; break;
                case "Forms": case "Dashboards": spec = "systemform name type objecttypecode formxml"; break;
                case "Views": spec = "savedquery name returnedtypecode fetchxml"; break;
                case "Charts": spec = "savedqueryvisualization name primaryentitytypecode datadescription presentationdescription"; break;
                case "Sitemap": spec = "sitemap sitemapname sitemapxml"; break;
                case "Model-driven apps": spec = "appmodule name uniquename versionnumber"; break;
                case "Security roles": spec = "role name businessunitid"; break;
                default: throw new ArgumentException(screen);
            }
            var fields = spec.Split(' ');
            var query = new QueryExpression(fields[0]) { ColumnSet = new ColumnSet(fields.Skip(1).ToArray()) };
            if (screen == "Forms") query.Criteria.AddCondition("objecttypecode", ConditionOperator.Equal, entity);
            if (screen == "Dashboards") query.Criteria.AddCondition("type", ConditionOperator.In, 0, 10, 13);
            if (screen == "Views") query.Criteria.AddCondition("returnedtypecode", ConditionOperator.Equal, entity);
            if (screen == "Charts") query.Criteria.AddCondition("primaryentitytypecode", ConditionOperator.Equal, entity);
            query.AddOrder(fields[1], OrderType.Ascending);
            return Records(Pages(service, query));
        }

        private static TreeNode Node(XElement element)
        {
            var title = new[] { "Title", "title", "name", "datafieldname", "Entity", "description", "Id" }
                .Select(k => (string)element.Attribute(k)).FirstOrDefault(v => !string.IsNullOrEmpty(v));
            var node = new TreeNode(element.Name.LocalName + (title == null ? "" : "   " + title)) { Tag = element };
            foreach (var child in element.Elements()) node.Nodes.Add(Node(child));
            return node;
        }

        private string CurrentTable()
        {
            return string.IsNullOrWhiteSpace(logical.Text) ? "account" : logical.Text.Trim();
        }

        private Control Browser(string screen)
        {
            FlowLayoutPanel bar;
            var page = Page(screen, out bar);
            var source = Input(CurrentTable());
            source.Width = 158;
            if (new[] { "Forms", "Views", "Charts", "Relationships" }.Contains(screen))
            {
                bar.Controls.Add(Caption("Table", 46));
                bar.Controls.Add(source);
                bar.Controls.Add(ActionButton("Use selection", 124, () => source.Text = CurrentTable()));
            }
            var view = ListGrid();
            var detail = Document("");
            var structure = new TreeView { Dock = DockStyle.Fill, BackColor = Surface, ForeColor = Ink,
                HideSelection = false, ItemHeight = 25 };
            var details = new SplitContainer { Dock = DockStyle.Fill, Width = 900, SplitterDistance = 305,
                BackColor = Line, Panel1Collapsed = true };
            details.Panel1.Controls.Add(structure);
            details.Panel2.Controls.Add(detail);
            Action preview = () => {
                var root = XElement.Parse(detail.Text, LoadOptions.SetLineInfo);
                if (root.Descendants().Any(x => x.Ancestors().Take(80).Count() == 80))
                    throw new System.Xml.XmlException("Too many nested levels to preview.");
                structure.Nodes.Clear();
                structure.Nodes.Add(Node(root));
                structure.Nodes[0].Expand();
                details.Panel1Collapsed = false;
            };
            structure.AfterSelect += (o, e) => {
                if (e.Node == null) return;
                int line = ((System.Xml.IXmlLineInfo)e.Node.Tag).LineNumber - 1;
                if (line < 0 || line >= detail.Lines.Length) return;
                detail.Select(detail.GetFirstCharIndexFromLine(line), detail.Lines[line].Length);
                detail.ScrollToCaret();
            };
            detail.HideSelection = false;
            var count = Caption("Click Load to read Dataverse.", 255);
            var split = new SplitContainer { Dock = DockStyle.Fill, Orientation = Orientation.Horizontal,
                Height = 520, SplitterDistance = 245, BackColor = Line };
            split.Panel1.Controls.Add(view);
            split.Panel2.Controls.Add(details);
            page.Controls.Add(split, 0, 1);
            var field = Picker("Detail field", 182);
            Action show = () => {
                if (page.Disposing || page.IsDisposed || structure.IsDisposed || view.Disposing) return;
                var row = view.CurrentRow?.DataBoundItem as DataRowView;
                if (row == null || field.SelectedItem == null) return;
                string raw = Convert.ToString(row[field.Text]);
                details.Panel1Collapsed = true;
                if (!raw.TrimStart().StartsWith("<")) { detail.Text = raw; return; }
                try { detail.Text = XElement.Parse(raw).ToString(); preview(); }
                catch (System.Xml.XmlException) { detail.Text = raw; }
            };
            view.SelectionChanged += (s,e) => show();
            field.SelectedIndexChanged += (s,e) => show();
            bar.Controls.Add(ActionButton("Load", 80, () => {
                var name = source.Text.Trim();
                Request(page, "Loading " + screen, svc => Browse(svc, screen, name), value => {
                    var data = (DataTable)value;
                    field.Items.Clear();
                    details.Panel1Collapsed = true;
                    detail.Clear();
                    view.DataSource = data;
                    foreach (DataGridViewColumn col in view.Columns)
                    {
                        field.Items.Add(col.Name);
                        if (col.Name.EndsWith("xml") || col.Name.EndsWith("description")) col.Visible = false;
                    }
                    if (field.Items.Count > 0)
                    {
                        int i = field.FindStringExact(screen == "Charts" ? "presentationdescription" :
                            screen == "Sitemap" ? "sitemapxml" : screen == "Views" ? "fetchxml" : "formxml");
                        field.SelectedIndex = Math.Max(i, 0);
                    }
                    count.Text = data.Rows.Count + " results";
                    show();
                });
            }, true));
            if (screen == "Solutions")
            {
                Action open = () => {
                    var selected = view.CurrentRow?.DataBoundItem as DataRowView;
                    if (selected == null) { MessageBox.Show("Load the solutions and select a row first."); return; }
                    string key = Convert.ToString(selected["uniquename"]);
                    Navigate("Tables & columns");
                    var choice = solutions.Items.Cast<Choice>().FirstOrDefault(x => x.Name == key);
                    if (choice == null) RefreshSolutions(key);
                    else { solutions.SelectedItem = choice; LoadTables(); }
                };
                view.SelectionChanged += (o, e) => openSelectedSolution = view.CurrentRow == null ? null : open;
                bar.Controls.Add(ActionButton("Open tables", 124, open, true));
                view.CellDoubleClick += (sender, e) => { if (e.RowIndex >= 0) open(); };
            }
            bar.Controls.Add(field);
            if (new[] { "Forms", "Charts", "Dashboards", "Views", "Sitemap" }.Contains(screen))
                bar.Controls.Add(ActionButton("Preview XML", 116, () => {
                try { preview(); } catch (Exception ex) { MessageBox.Show(ex.Message, "Check XML"); }
            }));
            if (screen != "Solutions") bar.Controls.Add(ActionButton("Open file", 95, () => OpenText(detail)));
            bar.Controls.Add(ActionButton("Save copy", 102, () => SaveText(screen + ".txt", detail.Text)));
            bar.Controls.Add(count);
            return page;
        }
        private static string Template(string screen, string name)
        {
            if (!System.Text.RegularExpressions.Regex.IsMatch(name, "^[a-zA-Z][a-zA-Z0-9_]*$"))
                throw new ArgumentException("Enter a logical table name, for example account.");
            if (screen == "JavaScript Studio")
                return "async function loadRows() {\r\n    const result = await Xrm.WebApi.retrieveMultipleRecords('" + name +
                    "', '?$top=25');\r\n    return result.entities;\r\n}";
            if (screen == "C# Plugin Studio")
                return "using Microsoft.Xrm.Sdk;\r\nusing System;\r\n\r\npublic class TablePlugin : IPlugin\r\n{\r\n" +
                    "    public void Execute(IServiceProvider provider)\r\n    {\r\n" +
                    "        var context = (IPluginExecutionContext)provider.GetService(typeof(IPluginExecutionContext));\r\n" +
                    "        if (context.PrimaryEntityName != \"" + name + "\") return;\r\n" +
                    "        var trace = (ITracingService)provider.GetService(typeof(ITracingService));\r\n" +
                    "        trace.Trace(context.MessageName);\r\n    }\r\n}";
            return "<fetch top=\"25\">\r\n  <entity name=\"" + name + "\">\r\n    <all-attributes />\r\n  </entity>\r\n</fetch>";
        }

        private static XElement LimitedQuery(string text)
        {
            var xml = XElement.Parse(text);
            if (xml.Name != "fetch" || xml.Element("entity") == null)
                throw new FormatException("Provide a FetchXML query with an entity.");
            int limit;
            if (xml.Attribute("count") != null) throw new FormatException("Use top instead of count for this preview.");
            if (!int.TryParse((string)xml.Attribute("top"), out limit) || limit < 1 || limit > 100)
                xml.SetAttributeValue("top", 100);
            return xml;
        }

        private Control EditorScreen(string screen)
        {
            FlowLayoutPanel bar;
            var page = Page(screen, out bar);
            var name = Input(CurrentTable());
            name.Width = 160;
            bool js = screen == "JavaScript Studio";
            bool cs = screen == "C# Plugin Studio";
            var editor = Document(Template(screen, "account"));
            var result = ListGrid();
            var count = Caption("Up to 100 rows", 175);
            var split = new SplitContainer { Dock = DockStyle.Fill, Height = 500,
                Orientation = Orientation.Horizontal, SplitterDistance = 200, BackColor = Line };
            split.Panel1.Controls.Add(editor);
            split.Panel2.Controls.Add(result);
            split.Panel2Collapsed = cs || js;
            page.Controls.Add(split, 0, 1);
            Action generate = () => {
                try { editor.Text = Template(screen, name.Text.Trim()); }
                catch (Exception e) { MessageBox.Show(e.Message); }
            };
            generate();
            bar.Controls.Add(Caption("Table", 50));
            bar.Controls.Add(name);
            bar.Controls.Add(ActionButton("Generate", 105, generate));
            if (!cs && !js)
            {
                bar.Controls.Add(ActionButton("Run FetchXML", 136, () => {
                    try
                    {
                        var fetch = LimitedQuery(editor.Text).ToString();
                        Request(page, "Running FetchXML", svc => Records(svc.RetrieveMultiple(new FetchExpression(fetch)).Entities),
                            value => { result.DataSource = value; count.Text = ((DataTable)value).Rows.Count + " rows"; });
                    }
                    catch (Exception ex) { MessageBox.Show(ex.Message); }
                }, true));
                if (screen == "Web API & FetchXML")
                    bar.Controls.Add(ActionButton("Copy API URL", 134, () => {
                        try
                        {
                            var xml = LimitedQuery(editor.Text);
                            string key = (string)xml.Element("entity").Attribute("name");
                            var url = organizationUrl;
                            if (string.IsNullOrEmpty(url)) throw new InvalidOperationException("Connect in XrmToolBox first.");
                            Request(page, "Resolving entity set", svc =>
                                ((RetrieveEntityResponse)svc.Execute(new RetrieveEntityRequest {
                                    LogicalName = key, EntityFilters = EntityFilters.Entity })).EntityMetadata.EntitySetName,
                                value => { Clipboard.SetText(url.TrimEnd('/') + "/api/data/v9.2/" + value +
                                    "?fetchXml=" + Uri.EscapeDataString(xml.ToString())); count.Text = "URL copied"; });
                        }
                        catch (Exception ex) { MessageBox.Show(ex.Message); }
                    }));
            }
            bar.Controls.Add(ActionButton("Open", 78, () => OpenText(editor)));
            bar.Controls.Add(ActionButton("Save", 78, () => SaveText("Studio" + (js ? ".js" : cs ? ".cs" : ".xml"), editor.Text)));
            if (!cs && !js) bar.Controls.Add(count);
            return page;
        }

        private string organizationUrl;

        private Control Options(string screen)
        {
            FlowLayoutPanel bar;
            var page = Page(screen, out bar);
            var list = Strip(true);
            page.Controls.Add(list, 0, 1);
            if (screen == "Settings")
            {
                list.Controls.Add(Caption("Grid row spacing", 240));
                foreach (int size in new[] { 30, 40, 52 })
                    list.Controls.Add(ActionButton(size + " pixels", 210, () => {
                        grid.RowTemplate.Height = size;
                        foreach (DataGridViewRow row in grid.Rows) row.Height = size;
                        Navigate("Tables & columns");
                    }));
                list.Controls.Add(Caption("Loaded DLL", 210));
                var location = Input(GetType().Assembly.Location);
                location.ReadOnly = true;
                location.Width = 750;
                list.Controls.Add(location);
            }
            if (screen == "Tools")
            {
                list.Controls.Add(ActionButton("Open local draft", 240, () => { Navigate("Tables & columns"); OpenDraft(); }));
                list.Controls.Add(ActionButton("Save local draft", 240, SaveDraft));
                list.Controls.Add(ActionButton("Download Diyal icon", 240, DownloadDiyalIcon));
            }
            if (screen == "Utilities")
            {
                var text = Document("");
                text.Dock = DockStyle.None;
                text.Size = new Size(720, 330);
                list.Controls.Add(text);
                list.Controls.Add(ActionButton("Format XML", 180, () => {
                    try { text.Text = XElement.Parse(text.Text).ToString(); }
                    catch (Exception ex) { MessageBox.Show(ex.Message); }
                }));
                list.Controls.Add(ActionButton("Generate GUID", 180, () => text.AppendText(Guid.NewGuid().ToString())));
            }
            if (screen == "Publish")
            {
                list.Controls.Add(Caption("Publish all pending server changes for one table. Local draft edits are excluded.", 800));
                var target = Input(logical.Text);
                list.Controls.Add(Caption("Logical table name"));
                list.Controls.Add(target);
                list.Controls.Add(ActionButton("Publish table", 210, () => {
                    string key = target.Text.Trim();
                    if (string.IsNullOrEmpty(organizationUrl) || string.IsNullOrEmpty(key)) {
                        MessageBox.Show("Connect and enter the table logical name."); return;
                    }
                    if (MessageBox.Show("Publish all pending server changes for " + key + " in " + organizationUrl +
                        "? This includes other makers' changes.", "Publish table", MessageBoxButtons.YesNo,
                        MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2) != DialogResult.Yes) return;
                    var xml = new XElement("importexportxml", new XElement("entities", new XElement("entity", key)));
                    Request(page, "Publishing table", svc => {
                        var request = new OrganizationRequest("PublishXml");
                        request["ParameterXml"] = xml.ToString();
                        return svc.Execute(request);
                    }, value => MessageBox.Show("Published " + key));
                }));
            }
            return page;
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
            grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.None;
            grid.SizeChanged += (o, args) => FitGrid();
            grid.DefaultCellStyle.WrapMode = DataGridViewTriState.False;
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

        private void FitGrid()
        {
            if (grid.Columns.Count < 5) return;
            int spare = Math.Max(0, grid.ClientSize.Width - 780);
            int[] widths = { 165, 190, 158, 148, 99 };
            for (int index = 0; index < widths.Length; index++)
                grid.Columns[index].Width = widths[index] + (index < 3 ? spare / 3 : 0);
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
                if (column.Visible)
                {
                    column.HeaderText = headers[column.Index];

                }
            }
            FitGrid();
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

        private void LoadSolutions() { RefreshSolutions(null); }

        private void RefreshSolutions(string requestedName)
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
                    if (IsDisposed || request != catalogVersion || args.Cancelled) return;
                    solutions.Items.Add(new Choice { Title = "All tables in environment" });
                    if (args.Error == null) solutions.Items.AddRange((Choice[])args.Result);
                    if (requestedName != null && args.Error == null)
                    {
                        var match = solutions.Items.Cast<Choice>().FirstOrDefault(x => x.Name == requestedName);
                        if (match == null) { hint.Text = "Solution unavailable. Refresh the list."; return; }
                        solutions.SelectedItem = match;
                        LoadTables();
                        return;
                    }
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
                    if (IsDisposed || request != catalogVersion || args.Cancelled) return;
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
                    if (args.Cancelled) return;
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
            organizationUrl = detail?.WebApplicationUrl;
            openSelectedSolution = null;
            if (hadService && mainLayout != null)
            {
                Navigate("Tables & columns");
                foreach (var key in screens.Keys.Where(k => k != "Tables & columns").ToArray())
                {
                    screens[key].Dispose();
                    screens.Remove(key);
                }
            }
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
