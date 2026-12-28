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
        private readonly Label environment = Caption("Environment  ·  Offline", 330);
        private int connectionVersion;
        public MyPluginControl()
        {
            InitializeComponent();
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

            var tabs = new TabControl { Dock = DockStyle.Fill };
            var js = new TabPage("JavaScript Studio");
            var api = new TabPage("Web API && FetchXML");
            js.Controls.Add(JavaScriptStudio());
            api.Controls.Add(ApiStudio());
            tabs.TabPages.AddRange(new[] { js, api });
            Controls.Add(tabs);
            var header = new Panel { Dock = DockStyle.Top, Height = 52, BackColor = Surface,
                Padding = new Padding(10, 6, 10, 6) };
            var logo = new PictureBox { Dock = DockStyle.Left, Width = 40,
                SizeMode = PictureBoxSizeMode.Zoom, AccessibleName = "Diyal" };
            using (var stream = new MemoryStream(Convert.FromBase64String(DiyalIcons.Big)))
            using (var source = Image.FromStream(stream))
                logo.Image = new Bitmap(source);
            logo.Disposed += (s, args) => logo.Image.Dispose();
            var title = Caption("Dataverse Logic Studio", 265);
            title.Dock = DockStyle.Left;
            title.Padding = new Padding(10, 0, 0, 0);
            title.Font = new Font("Segoe UI", 13, FontStyle.Bold);
            environment.Dock = DockStyle.Fill;
            environment.TextAlign = ContentAlignment.MiddleRight;
            header.Controls.AddRange(new Control[] { environment, title, logo });
            Controls.Add(header);
        }

        private static TextBox Document(string value)
        {
            var text = Input("");
            text.Multiline = true;
            text.MaxLength = 0;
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

        private void Request(Control owner, string message, Func<IOrganizationService,object> work, Action<object> done, Action finished = null)
        {
            if (Service == null) { MessageBox.Show("Connect to Dataverse in XrmToolBox, then try again."); return; }
            var version = connectionVersion;
            var service = Service;
            WorkAsync(new WorkAsyncInfo {
                Message = message, Work = (w, a) => a.Result = work(service),
                PostWorkCallBack = a => {
                    if (IsDisposed || owner.IsDisposed || version != connectionVersion) return;
                    finished?.Invoke();
                    if (a.Cancelled) return;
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


        private string organizationUrl;
        public override void UpdateConnection(IOrganizationService newService, ConnectionDetail detail,
            string actionName, object parameter)
        {
            base.UpdateConnection(newService, detail, actionName, parameter);
            organizationUrl = detail?.WebApplicationUrl;

            connectionVersion++;
            resetStudio?.Invoke();
            resetApi?.Invoke();
            environment.Text = "Environment  ·  " + (detail?.WebApplicationUrl ?? "Offline");
        }

    }
}
