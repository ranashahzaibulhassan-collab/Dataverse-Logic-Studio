using Dataverse_Logic_Studio;
using System;
using System.IO;
using System.Xml.Linq;

var query = new ApiQuery {
    Table = "account", Set = "accounts", Primary = "accountid", Version = "9.2",
    Columns = new[] { "name", "ownerid" }, Expand = Array.Empty<string>(),
    Top = 25, Count = true, Formatted = true, Token = true, Synchronous = false,
    Caller = Guid.NewGuid().ToString(), Root = "https://example.org/"
};
query.Lookups.Add("ownerid");
void Check(bool pass, string label) {
    if (!pass) throw new Exception(label);
}
foreach (var single in new[] { false, true }) {
    query.Id = single ? Guid.NewGuid().ToString() : null;
    foreach (var format in ApiQuery.Formats) {
        var text = query.Render(format);
        Check(text.Contains(single ? query.Id : "25"), format);
        if (format == "FetchXML") {
            var entity = XElement.Parse(text).Element("entity");
            Check(entity.Attribute("name").Value == "account" && text.Contains("ownerid"), format);
            Check((entity.Element("filter") != null) == single, format);
        } else Check(text.Contains("_ownerid_value"), format);
        if (format == "Fetch" || format == "XHR" || format == "jQuery")
            Check(text.Contains("accessToken") && text.Contains(query.Caller) && text.Contains("FormattedValue"), format);
        if (format == "API URL") Check(text.Contains("$count=true") != single, format);
        if (args.Length > 0 && Array.IndexOf(ApiQuery.Formats, format) < 5)
            File.WriteAllText(Path.Combine(args[0], single + format + ".js"), text);
    }
}
query.Expand = new[] { "primarycontactid" };
Check(query.Render("Xrm.WebApi").Contains("$expand=primarycontactid"), "expansion");
query.Id = "invalid";
try { query.Render("API URL"); throw new Exception("Invalid ID accepted"); } catch (ArgumentException) {}
Console.WriteLine("Passed 18 output cases, expansion and GUID validation.");
