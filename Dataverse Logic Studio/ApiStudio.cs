using Microsoft.Xrm.Sdk.Messages;
using Microsoft.Xrm.Sdk.Metadata;
using Microsoft.Xrm.Sdk.Query;
using Newtonsoft.Json;
using System;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using System.Xml.Linq;

namespace Dataverse_Logic_Studio
{
    public partial class MyPluginControl
    {
        private Action resetApi;

        private static string[] Names(string text) => text.Split(',').Select(n => n.Trim())
            .Where(n => n.Length > 0).Distinct().ToArray();

        private static void ChooseNames(string title, string[] names, TextBox target)
        {
            using (var dialog = new Form { Text = title, Width = 510, Height = 500, StartPosition = FormStartPosition.CenterParent })
            {
                var list = new CheckedListBox { Dock = DockStyle.Fill, CheckOnClick = true, HorizontalScrollbar = true };
                var selected = Names(target.Text);
                foreach (string n in names.Distinct().OrderBy(n => n)) list.Items.Add(n, selected.Contains(n));
                var apply = new Button { Text = "Apply selection", Dock = DockStyle.Bottom, Height = 38, DialogResult = DialogResult.OK };
                dialog.Controls.Add(list);
                dialog.Controls.Add(apply);
                if (dialog.ShowDialog() == DialogResult.OK) target.Text = string.Join(",", list.CheckedItems.Cast<string>());
            }
        }

        private static void ChooseRelationships(EntityMetadata metadata, TextBox expand)
        {
            var nav = metadata.OneToManyRelationships.Select(r => r.ReferencedEntityNavigationPropertyName)
                .Concat(metadata.ManyToOneRelationships.Select(r => r.ReferencingEntityNavigationPropertyName))
                .Concat(metadata.ManyToManyRelationships.SelectMany(r => new[] {
                    r.Entity1LogicalName == metadata.LogicalName ? r.Entity1NavigationPropertyName : null,
                    r.Entity2LogicalName == metadata.LogicalName ? r.Entity2NavigationPropertyName : null }));
            ChooseNames("Expand related records", nav.Where(n => !string.IsNullOrEmpty(n)).ToArray(), expand);
        }

        private Control ApiStudio()
        {
            var page = new SplitContainer { Dock = DockStyle.Fill, Width = 1060, SplitterDistance = 310, BackColor = Line };
            var rail = Strip(true);
            rail.Padding = new Padding(12);
            page.Panel1.Controls.Add(rail);
            var title = Caption("Request builder");
            title.Font = new Font("Segoe UI", 14, FontStyle.Bold);
            var operation = Choices("Request type", "Retrieve Multiple", "Retrieve by ID");
            var table = Choices("Table", "account");
            table.DropDownStyle = ComboBoxStyle.DropDown;
            var set = Input("accounts");
            var primary = Input("accountid");
            var record = Input("");
            var columns = Input("name,telephone1");
            var expand = Input("");
            var limit = new NumericUpDown { Minimum = 1, Maximum = 5000, Value = 25, Width = 245 };
            var version = Choices("API version", "9.2", "9.1", "9.0");
            var total = new CheckBox { Text = "Include count", Width = 240 };
            var formatted = new CheckBox { Text = "Formatted values", Checked = true, Width = 240 };
            var token = new CheckBox { Text = "Bearer token at runtime", Width = 245 };
            var sync = new CheckBox { Text = "Synchronous XHR", Width = 245 };
            var caller = Input("");
            EntityMetadata metadata = null;
            var tabs = new TabControl { Dock = DockStyle.Fill };
            page.Panel2.Controls.Add(tabs);
            Func<string, TabPage> view = label => {
                var tab = new TabPage(label) { BackColor = Surface };
                tabs.TabPages.Add(tab);
                return tab;
            };
            var generated = view("Code");
            var xml = view("FetchXML editor");
            var grid = view("Grid");
            var results = view("Results JSON");
            var code = Document("");
            code.ReadOnly = true;
            code.BackColor = Color.FromArgb(20, 32, 54);
            code.ForeColor = Color.FromArgb(218, 235, 255);
            var editor = Document("");
            var data = ListGrid();
            var json = Document("");
            json.ReadOnly = true;
            grid.Controls.Add(data);
            results.Controls.Add(json);
            var format = Choices("Output format", ApiQuery.Formats);
            format.Width = 182;
            var status = Caption("", 600);
            status.Dock = DockStyle.Bottom;
            status.Height = 45;
            var bar = Strip();
            var tools = Strip();
            foreach (var toolbar in new[] { bar, tools }) { toolbar.Dock = DockStyle.Top; toolbar.Height = 65; }
            generated.Controls.Add(code);
            generated.Controls.Add(bar);
            generated.Controls.Add(status);
            xml.Controls.Add(editor);
            xml.Controls.Add(tools);
            var info = Caption("Preview uses your current connection and returns up to 100 rows.");
            info.Dock = DockStyle.Bottom;
            xml.Controls.Add(info);
            Func<ApiQuery> query = () => {
                var q = new ApiQuery { Table = table.Text.Trim(), Set = set.Text.Trim(), Primary = primary.Text.Trim(),
                    Root = organizationUrl, Id = operation.SelectedIndex == 1 ? record.Text.Trim() : null,
                    Top = (int)limit.Value, Count = total.Checked, Formatted = formatted.Checked, Token = token.Checked,
                    Version = version.Text, Caller = caller.Text.Trim(), Synchronous = sync.Checked,
                    Columns = Names(columns.Text), Expand = Names(expand.Text) };
                if (metadata != null)
                    foreach (var attr in metadata.Attributes.OfType<LookupAttributeMetadata>()) q.Lookups.Add(attr.LogicalName);
                return q;
            };
            Action render = () => {
                var kind = format.Text;
                bool raw = kind == "Fetch" || kind == "jQuery" || kind == "XHR";
                formatted.Enabled = token.Enabled = caller.Enabled = raw;
                sync.Enabled = kind == "XHR";
                try
                {
                    code.Text = query().Render(kind);
                    status.Text = raw ? "HTTP headers apply to this snippet only." :
                        "Generated from request settings. Run previews from the FetchXML editor.";
                }
                catch (Exception ex) { code.Clear(); status.Text = ex.Message; }
            };
            string lastGenerated = "";
            Action buildXml = () => {
                try
                {
                    var text = query().Render("FetchXML");
                    if (editor.Text != lastGenerated && MessageBox.Show("Replace edited FetchXML?", "Request builder",
                        MessageBoxButtons.YesNo) != DialogResult.Yes) return;
                    editor.Text = lastGenerated = text;
                    editor.Modified = false;
                    tabs.SelectedTab = xml;
                }
                catch (Exception ex) { MessageBox.Show(ex.Message); }
            };
            bar.Controls.AddRange(new Control[] { format,
                Command("\uE8C8", "Copy", 88, () => { if (code.TextLength > 0) Clipboard.SetText(code.Text); }),
                Command("\uE74E", "Save", 87, () => SaveText("Request." + (format.Text == "FetchXML" ? "xml" :
                    format.SelectedIndex < 5 ? "js" : "txt"), code.Text)),
                Command("\uE8A5", "Build FetchXML", 160, buildXml, true) });
            tools.Controls.Add(Command("\uE768", "Run preview", 136, () => {
                try
                {
                    var fetch = LimitedQuery(editor.Text).ToString();
                    Request(page, "Running FetchXML", svc => svc.RetrieveMultiple(new FetchExpression(fetch)), value => {
                        if (fetch != LimitedQuery(editor.Text).ToString()) return;
                        var rows = ((Microsoft.Xrm.Sdk.EntityCollection)value).Entities;
                        data.DataSource = Records(rows);
                        json.Text = JsonConvert.SerializeObject(rows.Select(row => row.Attributes.ToDictionary(
                            pair => pair.Key, pair => Cell(row, pair.Key))), Formatting.Indented);
                        grid.Text = "Grid (" + rows.Count + ")";
                        tabs.SelectedTab = grid;
                    });
                }
                catch (Exception ex) { MessageBox.Show(ex.Message); }
            }, true));
            tools.Controls.Add(Command("\uE8C8", "Copy API URL", 148, () => {
                try
                {
                    var fetch = LimitedQuery(editor.Text);
                    var key = (string)fetch.Element("entity").Attribute("name");
                    var root = organizationUrl;
                    var v = version.Text;
                    if (string.IsNullOrEmpty(root)) throw new InvalidOperationException("Connect to Dataverse first.");
                    Request(page, "Resolving entity set", svc => ((RetrieveEntityResponse)svc.Execute(
                        new RetrieveEntityRequest { LogicalName = key, EntityFilters = EntityFilters.Entity })).EntityMetadata.EntitySetName,
                        value => { Clipboard.SetText(root.TrimEnd('/') + "/api/data/v" + v + "/" + value +
                            "?fetchXml=" + Uri.EscapeDataString(fetch.ToString())); info.Text = "Preview URL copied"; });
                }
                catch (Exception ex) { MessageBox.Show(ex.Message); }
            }));
            tools.Controls.Add(Command("\uE8E5", "Open", 88, () => { OpenText(editor); editor.Modified = true; }));
            tools.Controls.Add(Command("\uE74E", "Save", 88, () => SaveText("Studio.xml", editor.Text)));
            Action clearResults = () => {
                data.DataSource = null;
                json.Clear();
                grid.Text = "Grid";
                info.Text = "Preview uses your current connection and returns up to 100 rows.";
            };
            editor.TextChanged += (s, e) => clearResults();
            var tableSets = new System.Collections.Generic.Dictionary<string, EntityMetadata>();
            var load = Command("\uE72C", "Load tables", 245, () => {
                Request(page, "Loading tables", svc => ((RetrieveAllEntitiesResponse)svc.Execute(
                    new RetrieveAllEntitiesRequest { EntityFilters = EntityFilters.Entity })).EntityMetadata
                    .OrderBy(m => m.LogicalName).ToArray(), value => {
                        var name = table.Text;
                        table.Items.Clear();
                        tableSets = ((EntityMetadata[])value).ToDictionary(m => m.LogicalName);
                        table.Items.AddRange(tableSets.Keys.OrderBy(n => n).ToArray());
                        table.Text = name;
                    });
            });
            Action<bool> pickMetadata = pickColumns => {
                var name = table.Text.Trim();
                Request(page, "Loading columns and relationships", svc => ((RetrieveEntityResponse)svc.Execute(
                    new RetrieveEntityRequest { LogicalName = name, EntityFilters = EntityFilters.Entity |
                        EntityFilters.Attributes | EntityFilters.Relationships })).EntityMetadata, value => {
                        if (table.Text.Trim() != name) return;
                        metadata = (EntityMetadata)value;
                        set.Text = metadata.EntitySetName;
                        primary.Text = metadata.PrimaryIdAttribute;
                        if (pickColumns)
                            ChooseNames("Select columns", metadata.Attributes.Where(a => a.IsValidForRead == true)
                                .Select(a => a.LogicalName).ToArray(), columns);
                        else
                            ChooseRelationships(metadata, expand);
                        render();
                    });
            };
            var fields = Command("\uE8FD", "Choose columns", 245, () => pickMetadata(true));
            var relations = Command("\uE71B", "Choose relationships", 245, () => pickMetadata(false));
            var idLabel = Caption("Record GUID");
            var primaryLabel = Caption("Primary ID column");
            rail.Controls.AddRange(new Control[] { title, operation, load, Caption("Table"), table,
                Caption("Entity set"), set, idLabel, record, primaryLabel, primary, fields, columns,
                relations, expand, Caption("Top count  ·  1–5000"), limit, total, Caption("API version"), version,
                Caption("HTTP options"), formatted, token, sync, Caption("Impersonate user GUID (optional)"), caller });
            Action toggle = () => {
                bool single = operation.SelectedIndex == 1;
                record.Visible = idLabel.Visible = primary.Visible = primaryLabel.Visible = single;
                total.Enabled = limit.Enabled = !single;
                render();
            };
            operation.SelectedIndexChanged += (s, e) => toggle();
            table.TextChanged += (s, e) => {
                metadata = null;
                EntityMetadata entity;
                tableSets.TryGetValue(table.Text, out entity);
                set.Text = entity?.EntitySetName ?? (table.Text == "account" ? "accounts" : "");
                primary.Text = entity?.PrimaryIdAttribute ?? (table.Text == "account" ? "accountid" : "");
                columns.Clear();
                expand.Clear();
                render();
            };
            foreach (var input in new Control[] { set, primary, columns, expand, record, caller, format, version })
                input.TextChanged += (s, e) => render();
            foreach (var box in new[] { token, formatted, total, sync }) box.CheckedChanged += (s, e) => render();
            limit.ValueChanged += (s, e) => render();
            resetApi = () => {
                metadata = null;
                clearResults();
                tableSets.Clear();
                table.Items.Clear();
                caller.Clear();
                render();
            };
            toggle();
            editor.Text = lastGenerated = query().Render("FetchXML");
            return page;
        }
    }
}
