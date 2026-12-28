using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using System.Xml.Linq;

namespace Dataverse_Logic_Studio
{
    internal sealed class ApiQuery
    {
        internal string Table, Set, Primary, Root, Version, Caller, Id;
        internal int Top;
        internal bool Count, Formatted, Token, Synchronous;
        internal string[] Columns, Expand;
        internal readonly HashSet<string> Lookups = new HashSet<string>();
        internal static readonly string[] Formats = { "Xrm.WebApi", "Fetch", "jQuery", "XHR", "Power Pages",
            "Power Automate", "Power Query (M)", "API URL", "FetchXML" };

        private static string Quote(string value) => JsonConvert.ToString(value);
        private static string Check(string name)
        {
            if (!Regex.IsMatch(name ?? "", @"^[a-zA-Z_][a-zA-Z0-9_]*\z"))
                throw new ArgumentException("Check the table, entity set, columns and navigation property names.");
            return name;
        }

        internal string Render(string format)
        {
            Check(Table);
            bool single = Id != null;
            Guid guid;
            if (single && !Guid.TryParse(Id, out guid)) throw new ArgumentException("Enter a record GUID.");
            var key = single ? Guid.Parse(Id).ToString() : "";
            var fields = Columns.Select(Check).ToArray();
            var select = string.Join(",", fields.Select(c => Lookups.Contains(c) ? "_" + c + "_value" : c));
            var expand = string.Join(",", Expand.Select(Check));
            if (format == "FetchXML")
            {
                if (expand.Length > 0) throw new ArgumentException("Navigation expansions are OData only. Clear them or add link-entity in the FetchXML editor.");
                var entity = new XElement("entity", new XAttribute("name", Table));
                if (fields.Length == 0) entity.Add(new XElement("all-attributes"));
                foreach (var column in fields) entity.Add(new XElement("attribute", new XAttribute("name", column)));
                if (single) entity.Add(new XElement("filter", new XElement("condition", new XAttribute("attribute", Check(Primary)),
                    new XAttribute("operator", "eq"), new XAttribute("value", key))));
                return new XElement("fetch", new XAttribute("top", single ? 1 : Top), entity).ToString();
            }
            var options = new List<string>();
            if (select != "") options.Add("$select=" + select);
            if (expand != "") options.Add("$expand=" + expand);
            if (!single)
            {
                options.Add("$top=" + Top);
                if (Count) options.Add("$count=true");
            }
            var query = options.Count == 0 ? "" : "?" + string.Join("&", options);
            if (format == "Xrm.WebApi")
            {
                var call = single ? "retrieveRecord(" + Quote(Table) + ", " + Quote(key) :
                    "retrieveMultipleRecords(" + Quote(Table);
                if (query.Length > 0) call += ",\r\n        " + Quote(query);
                return "async function loadData() {\r\n    const result = await Xrm.WebApi." + call +
                    ");\r\n    return " + (single || Count ? "result" : "result.entities") + ";\r\n}";
            }
            var path = Check(Set) + (single ? "(" + key + ")" : "") + query;
            var relative = "/api/data/v" + Version + "/" + path;
            var url = string.IsNullOrEmpty(Root) ? relative : Root.TrimEnd('/') + relative;
            var headers = new Dictionary<string,string> { ["Accept"] = "application/json" };
            if (Formatted) headers["Prefer"] = "odata.include-annotations=\"OData.Community.Display.V1.FormattedValue\"";
            if (!string.IsNullOrEmpty(Caller))
            {
                if (!Guid.TryParse(Caller, out guid)) throw new ArgumentException("Enter a valid system user GUID.");
                headers["MSCRMCallerID"] = guid.ToString();
            }
            var json = JsonConvert.SerializeObject(headers, Formatting.Indented);
            var setup = "const headers = " + json + ";\r\n" +
                (Token ? "headers.Authorization = \"Bearer \" + accessToken; // Supply at runtime\r\n" : "");
            switch (format)
            {
                case "API URL": return url;
                case "Fetch": return setup + "fetch(" + Quote(url) + ", { headers })\r\n" +
                    "    .then(r => { if (!r.ok) throw new Error(r.statusText); return r.json(); })\r\n" +
                    "    .then(console.log).catch(console.error);";
                case "jQuery": return setup + "$.ajax({ url: " + Quote(url) +
                    ", method: \"GET\", headers })\r\n    .done(console.log).fail(console.error);";
                case "XHR": return setup + "const xhr = new XMLHttpRequest();\r\nxhr.open(\"GET\", " +
                    Quote(url) + ", " + (Synchronous ? "false" : "true") + ");\r\n" +
                    "Object.keys(headers).forEach(k => xhr.setRequestHeader(k, headers[k]));\r\n" +
                    "xhr.onload = () => xhr.status === 200 ? console.log(JSON.parse(xhr.responseText)) : console.error(xhr.status);\r\n" +
                    "xhr.onerror = () => console.error('Network error');\r\nxhr.send();";
                case "Power Pages": return "// Requires the Power Pages webapi.safeAjax wrapper and table permissions.\r\n" +
                    "webapi.safeAjax({ type: \"GET\", url: " + Quote("/_api/" + path) +
                    ", contentType: \"application/json\" })\r\n    .done(console.log).fail(console.error);";
                case "Power Automate": return "Dataverse — " + (single ? "Get a row by ID" : "List rows") +
                    "\r\nTable name: " + Set + (single ? "\r\nRow ID: " + key : "\r\nRow count: " + Top) +
                    "\r\nSelect columns: " + select + "\r\nExpand query: " + expand;
                case "Power Query (M)":
                    if (string.IsNullOrEmpty(Root)) throw new ArgumentException("Connect to Dataverse to resolve the absolute URL.");
                    return "let\r\n    Source = OData.Feed(\"" + url.Replace("\"", "\"\"") +
                        "\", null, [Implementation=\"2.0\"])\r\nin\r\n    Source";
                default: throw new ArgumentException("Unknown output format.");
            }
        }
    }
}
