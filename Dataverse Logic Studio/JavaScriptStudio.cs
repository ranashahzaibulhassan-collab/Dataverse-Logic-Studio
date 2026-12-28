using Microsoft.Xrm.Sdk;
using System;
using System.Drawing;
using System.Linq;
using System.Text.RegularExpressions;
using System.Windows.Forms;

namespace Dataverse_Logic_Studio
{
    public partial class MyPluginControl
    {
        private Action resetStudio;

        private static ComboBox Choices(string label, params string[] values)
        {
            var box = new ComboBox { AccessibleName = label, Width = 250, DropDownWidth = 360,
                DropDownStyle = ComboBoxStyle.DropDownList };
            box.Items.AddRange(values);
            if (values.Length > 0) box.SelectedIndex = 0;
            return box;
        }

        private static Button Command(string icon, string text, int width, Action click, bool primary = false)
        {
            var b = ActionButton(text, width, click);
            var glyph = Caption(icon, 24);
            glyph.Font = new Font("Segoe MDL2 Assets", 12);
            glyph.TextAlign = ContentAlignment.MiddleCenter;
            glyph.Dock = DockStyle.Left;
            glyph.Click += (s, e) => b.PerformClick();
            b.Padding = new Padding(4, 0, 0, 0);
            b.TextAlign = ContentAlignment.MiddleRight;
            b.BackColor = primary ? Color.FromArgb(27, 91, 202) : PanelColor;
            b.ForeColor = glyph.ForeColor = primary ? Surface : Ink;
            b.FlatAppearance.BorderSize = 0;
            b.Controls.Add(glyph);
            return b;
        }

        private Control JavaScriptStudio()
        {
            var page = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 4,
                BackColor = PanelColor, Padding = new Padding(6) };
            foreach (var height in new[] { 62, 62, 0, 36 })
                page.RowStyles.Add(height == 0 ? new RowStyle(SizeType.Percent, 100) : new RowStyle(SizeType.Absolute, height));
            var top = Strip();
            var bar = Strip();
            var status = Caption("Load solutions to browse JavaScript web resources.");
            status.Dock = DockStyle.Fill;
            var split = new SplitContainer { Width = 960, Dock = DockStyle.Fill, SplitterDistance = 286, BackColor = Line };
            page.Controls.Add(top, 0, 0);
            page.Controls.Add(bar, 0, 1);
            page.Controls.Add(split, 0, 2);
            page.Controls.Add(status, 0, 3);
            var builder = Strip(true);
            builder.Padding = new Padding(12);
            var editor = Document("");
            editor.BackColor = Color.FromArgb(20, 32, 54);
            editor.ForeColor = Color.FromArgb(218, 235, 255);
            editor.ReadOnly = true;
            split.Panel1.Controls.Add(builder);
            split.Panel2.Controls.Add(editor);

            var solutions = Choices("Solution");
            var files = Choices("JavaScript web resource");
            var name = Input("");
            name.Width = 295;
            name.ReadOnly = true;
            var title = Caption("Action builder");
            title.Font = new Font("Segoe UI", 13, FontStyle.Bold);
            var events = Choices("Event", "onLoad", "onChange");
            var actions = Choices("Action", ScriptBuilder.Actions.Select(x => x.Split('|')[1]).ToArray());
            builder.Controls.AddRange(new Control[] { title, Caption("Event"), events, Caption("Action"), actions });
            var labels = Enumerable.Range(0, 3).Select(i => Caption("")).ToArray();
            var inputs = labels.Select(x => Input("")).ToArray();
            for (int i = 0; i < inputs.Length; i++)
            {
                builder.Controls.Add(labels[i]);
                builder.Controls.Add(inputs[i]);
            }
            Func<string[]> action = () => ScriptBuilder.Actions[actions.SelectedIndex].Split('|');
            Action showInputs = () => {
                var spec = action();
                for (int i = 0; i < inputs.Length; i++)
                {
                    var key = spec.ElementAtOrDefault(i + 3);
                    labels[i].Visible = inputs[i].Visible = key != null && !key.StartsWith("=");
                    inputs[i].AccessibleName = labels[i].Text = key;
                    inputs[i].Clear();
                }
            };
            actions.SelectedIndexChanged += (s, e) => showInputs();
            showInputs();

            Entity solution = null;
            Guid id = Guid.Empty;
            string original = null, baseline = "", prefix = "";
            bool draft = false;
            Func<bool> dirty = () => draft || editor.Text != baseline;
            Func<bool> discard = () => !dirty() || MessageBox.Show("Discard unsaved JavaScript changes?",
                "JavaScript Studio", MessageBoxButtons.YesNo) == DialogResult.Yes;
            Action sync = null;
            Action<string, Func<IOrganizationService, object>, Action<object>> run = (message, work, done) => {
                if (Service == null) { MessageBox.Show("Connect to Dataverse in XrmToolBox first."); return; }
                page.Enabled = false;
                Request(page, message, work, value => { done(value); sync(); }, () => page.Enabled = true);
            };
            var add = Command("\uE710", "Add action", 248, () => {
                try
                {
                    var statement = ScriptBuilder.Statement(action(), inputs.Select(x => x.Text).ToArray());
                    var script = ScriptBuilder.Add(editor.Text, events.Text, statement);
                    int at = script.IndexOf(statement, script.IndexOf(events.Text + "(executionContext) {", StringComparison.Ordinal), StringComparison.Ordinal);
                    editor.Text = script;
                    editor.Select(at, statement.Length);
                    editor.Focus();
                    editor.ScrollToCaret();
                }
                catch (Exception ex) { MessageBox.Show(ex.Message); }
            }, true);
            builder.Controls.Add(add);
            builder.Controls.Add(Caption("Use logical names from your form."));
            var open = Command("\uE8E5", "Open", 88, () => {
                var resource = files.SelectedItem as Entity;
                if (resource == null || !discard()) return;
                run("Opening JavaScript", svc => WebResources.Read(svc, resource.Id), value => {
                    var text = WebResources.Utf8.GetString(Convert.FromBase64String((string)value));
                    draft = false;
                    original = (string)value;
                    id = resource.Id;
                    name.ReadOnly = true;
                    name.Text = resource.GetAttributeValue<string>("name");
                    editor.ReadOnly = false;
                    editor.Text = text;
                    baseline = editor.Text;
                    status.Text = "Opened latest version of " + name.Text;
                });
            });
            var create = Command("\uE8A5", "New JS", 102, () => {
                if (!discard()) return;
                id = Guid.Empty;
                original = null;
                draft = true;
                name.ReadOnly = false;
                name.Text = prefix + "Form.js";
                editor.ReadOnly = false;
                editor.Text = ScriptBuilder.Start(Guid.NewGuid().ToString("N").Substring(0, 10));
                sync();
                name.Focus();
                name.Select(prefix.Length, 4);
                status.Text = "Name your script and add actions. Register the handler shown in the first line on your form.";
            });
            var save = Command("\uE74E", "Save JS", 106, () => {
                string key = name.Text.Trim();
                if (draft && (!key.StartsWith(prefix, StringComparison.Ordinal) ||
                    !Regex.IsMatch(key, @"^[A-Za-z0-9_]+(?:/[A-Za-z0-9_]+)*\.js$") || key == prefix + ".js"))
                { MessageBox.Show("Use a name like " + prefix + "scripts/Form.js"); return; }
                if (string.IsNullOrWhiteSpace(editor.Text)) { MessageBox.Show("The script is empty."); return; }
                string content = Convert.ToBase64String(WebResources.Utf8.GetBytes(editor.Text));
                var unique = solution.GetAttributeValue<string>("uniquename");
                var target = id;
                var previous = original;
                run("Saving JavaScript", svc => WebResources.Save(svc, unique, target, key, previous, content), value => {
                    id = (Guid)value;
                    original = content;
                    baseline = editor.Text;
                    name.ReadOnly = true;
                    name.Text = key;
                    if (draft)
                    {
                        files.Items.Add(new Entity("webresource", id) { ["name"] = key });
                        files.SelectedIndex = files.Items.Count - 1;
                    }
                    draft = false;
                    status.Text = "Saved " + key + "  ·  Ready to publish";
                });
            }, true);
            var publish = Command("\uE898", "Publish", 106, () => {
                if (MessageBox.Show("Publish " + name.Text + " in " + organizationUrl +
                    "? This affects every form using this resource.", "Publish JavaScript",
                    MessageBoxButtons.YesNo) != DialogResult.Yes) return;
                var target = id;
                var previous = original;
                run("Publishing JavaScript", svc => { WebResources.Publish(svc, target, previous); return null; },
                    value => status.Text = "Published " + name.Text);
            });
            sync = () => {
                open.Enabled = files.SelectedIndex >= 0;
                create.Enabled = solution != null;
                save.Enabled = solution != null && !editor.ReadOnly && dirty();
                publish.Enabled = id != Guid.Empty && !dirty();
                builder.Enabled = !editor.ReadOnly && editor.Text.Contains("// Add actions here");
            };
            Action clear = () => {
                id = Guid.Empty;
                original = null;
                draft = false;
                baseline = "";
                editor.ReadOnly = name.ReadOnly = true;
                editor.Clear();
                name.Clear();
                files.Items.Clear();
                sync();
            };
            resetStudio = () => {
                page.Enabled = true;
                solutions.Items.Clear();
                solution = null;
                if (!dirty()) clear();
                else
                {
                    files.Items.Clear();
                    id = Guid.Empty;
                    editor.ReadOnly = name.ReadOnly = true;
                    sync();
                }
                status.Text = dirty() ? "Connection changed. Export your draft before reloading." : "Load solutions to begin.";
            };
            var load = Command("\uE72C", "Load solutions", 152, () => {
                if (!discard()) return;
                run("Loading solutions", svc => WebResources.List(svc, null).ToArray(), value => {
                    solution = null;
                    clear();
                    solutions.Items.Clear();
                    solutions.Items.AddRange((Entity[])value);
                    status.Text = "Select an unmanaged solution  ·  " + solutions.Items.Count + " available";
                });
            });
            solutions.Format += (s, e) => {
                var row = (Entity)e.ListItem;
                e.Value = row["friendlyname"] + " (" + row["uniquename"] + ")";
            };
            files.Format += (s, e) => e.Value = ((Entity)e.ListItem)["name"];
            solutions.FormattingEnabled = files.FormattingEnabled = true;
            solutions.SelectionChangeCommitted += (s, e) => {
                var selected = solutions.SelectedItem as Entity;
                if (selected == null || selected == solution) return;
                if (!discard()) { solutions.SelectedItem = solution; return; }
                solutions.SelectedItem = solution;
                run("Loading JavaScript resources", svc => WebResources.List(svc, selected.Id).ToArray(), value => {
                    prefix = selected.GetAttributeValue<AliasedValue>("pub.customizationprefix").Value + "_";
                    solution = selected;
                    solutions.SelectedItem = solution;
                    clear();
                    files.Items.AddRange((Entity[])value);
                    if (files.Items.Count > 0) files.SelectedIndex = 0;
                    status.Text = files.Items.Count + " scripts  ·  Open a resource or create new JS";
                    sync();
                });
            };
            files.SelectedIndexChanged += (s, e) => sync();
            editor.TextChanged += (s, e) => {
                if (dirty()) status.Text = "Unsaved changes  ·  " + name.Text;
                sync();
            };
            top.Controls.AddRange(new Control[] { load, Caption("Solution", 72), solutions, Caption("Script", 52), files, open, create });
            bar.Controls.AddRange(new Control[] { Caption("Resource", 80), name, save, publish,
                Command("\uE896", "Export", 96, () => SaveText(System.IO.Path.GetFileName(name.Text), editor.Text)),
                Command("\uE8C8", "Copy", 88, () => { if (editor.TextLength > 0) Clipboard.SetText(editor.Text); }) });
            sync();
            return page;
        }
    }
}
