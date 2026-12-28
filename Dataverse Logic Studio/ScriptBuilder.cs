using Newtonsoft.Json;
using System;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;

namespace Dataverse_Logic_Studio
{
    internal static class ScriptBuilder
    {
        internal static readonly string[] Actions = {
            "Field|Hide field|ui.controls.hide|Field name",
            "Field|Show field|ui.controls.show|Field name",
            "Field|Enable field|ui.controls.enable|Field name",
            "Field|Disable field|ui.controls.disable|Field name",
            "Field|Set focus|ui.controls.focus|Field name",
            "Field|Change label|ui.controls.label|Field name|Label",
            "Field|Require field|data.entity.attributes.required|Field name|=required",
            "Field|Make optional|data.entity.attributes.required|Field name|=none",
            "Field|Recommend field|data.entity.attributes.required|Field name|=recommended",
            "Field|Set text|data.entity.attributes.set|Field name|Value",
            "Field|Clear value|data.entity.attributes.clear|Field name",
            "Field|Show error|ui.controls.notify|Field name|Message|Message ID",
            "Field|Clear error|ui.controls.clearNotification|Field name|Message ID",
            "Layout|Hide tab|ui.tabs.hide|Tab name",
            "Layout|Show tab|ui.tabs.show|Tab name",
            "Layout|Expand tab|ui.tabs.expand|Tab name",
            "Layout|Collapse tab|ui.tabs.collapse|Tab name",
            "Layout|Hide section|ui.tabs.sections.hide|Tab name|Section name",
            "Layout|Show section|ui.tabs.sections.show|Tab name|Section name",
            "Layout|Hide quick view|ui.quickForms.hide|Quick view name",
            "Layout|Show quick view|ui.quickForms.show|Quick view name",
            "Layout|Refresh quick view|ui.quickForms.refresh|Quick view name",
            "Form|Show message|ui.notify|Message|=INFO|Message ID",
            "Form|Clear message|ui.clearNotification|Message ID",
            "Form|Hide navigation item|ui.navigation.items.hide|Item name",
            "Form|Show navigation item|ui.navigation.items.show|Item name",
            "Form|Switch form|ui.formSelector.navigate|Form GUID",
            "Form|Hide process|ui.process.hide",
            "Form|Show process|ui.process.show"
        };

        internal static string Start(string name)
        {
            string library;
            using (var reader = new StreamReader(typeof(ScriptBuilder).Assembly.GetManifestResourceStream("FormLibrary.js")))
                library = reader.ReadToEnd();
            var symbol = "DLS_" + Regex.Replace(name, "[^a-zA-Z0-9_]", "_");
            var lines = library.Substring(library.IndexOf("var DLS =", StringComparison.Ordinal))
                .Replace("DLS", symbol).Replace("\r", "").Split('\n')
                .Where(line => !line.TrimStart().StartsWith("//") && line.Trim().Length > 0)
                .Select(line => line.Contains("const form = ") ? line + "\r\n        // Add actions here" : line);
            return "// Register " + symbol + ".onLoad or " + symbol +
                ".onChange and pass execution context.\r\n" + string.Join("\r\n", lines);
        }

        internal static string Statement(string[] action, string[] inputs)
        {
            var values = action.Skip(3).Select((key, i) => key.StartsWith("=") ? key.Substring(1) : inputs[i]).ToArray();
            if (values.Any(string.IsNullOrWhiteSpace)) throw new ArgumentException("Complete the action inputs.");
            return "form." + action[2] + "(" + string.Join(", ", values.Select(v => JsonConvert.ToString(v))) + ");";
        }

        internal static string Add(string script, string handler, string statement)
        {
            var start = script.IndexOf(handler + "(executionContext) {", StringComparison.Ordinal);
            var end = start < 0 ? -1 : script.IndexOf("    },", start, StringComparison.Ordinal);
            var index = start < 0 ? -1 : script.IndexOf("        // Add actions here", start, StringComparison.Ordinal);
            if (index < 0 || index >= end)
                throw new InvalidOperationException("This script has no builder marker for this event. Edit it directly or create a new JS resource.");
            return script.Insert(index, "        " + statement + "\r\n");
        }
    }
}
