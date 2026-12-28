using Microsoft.Xrm.Sdk;
using Microsoft.Xrm.Sdk.Messages;
using Microsoft.Xrm.Sdk.Query;
using System;
using System.Collections.Generic;
using System.Text;

namespace Dataverse_Logic_Studio
{
    internal static class WebResources
    {
        internal static IEnumerable<Entity> List(IOrganizationService service, Guid? solution)
        {
            var query = new QueryExpression(solution.HasValue ? "webresource" : "solution")
            {
                ColumnSet = solution.HasValue ? new ColumnSet("name") : new ColumnSet("friendlyname", "uniquename"),
                PageInfo = new PagingInfo { Count = 1000, PageNumber = 1 }
            };
            if (solution.HasValue)
            {
                query.Criteria.AddCondition("webresourcetype", ConditionOperator.Equal, 3);
                var link = query.AddLink("solutioncomponent", "webresourceid", "objectid");
                link.LinkCriteria.AddCondition("solutionid", ConditionOperator.Equal, solution.Value);
                link.LinkCriteria.AddCondition("componenttype", ConditionOperator.Equal, 61);
                query.AddOrder("name", OrderType.Ascending);
            }
            else
            {
                query.Criteria.AddCondition("ismanaged", ConditionOperator.Equal, false);
                query.Criteria.AddCondition("isvisible", ConditionOperator.Equal, true);
                var publisher = query.AddLink("publisher", "publisherid", "publisherid");
                publisher.EntityAlias = "pub";
                publisher.Columns = new ColumnSet("customizationprefix");
                query.AddOrder("friendlyname", OrderType.Ascending);
                query.AddOrder("solutionid", OrderType.Ascending);
            }
            while (true)
            {
                var page = service.RetrieveMultiple(query);
                foreach (var item in page.Entities) yield return item;
                if (!page.MoreRecords) yield break;
                query.PageInfo.PageNumber++;
                query.PageInfo.PagingCookie = page.PagingCookie;
            }
        }

        internal static readonly Encoding Utf8 = new UTF8Encoding(false, true);

        internal static string Read(IOrganizationService service, Guid id)
        {
            var request = new OrganizationRequest("RetrieveUnpublished");
            request["Target"] = new EntityReference("webresource", id);
            request["ColumnSet"] = new ColumnSet("content", "webresourcetype");
            var row = (Entity)service.Execute(request)["Entity"];
            if (row.GetAttributeValue<OptionSetValue>("webresourcetype")?.Value != 3)
                throw new InvalidOperationException("Select a JavaScript web resource.");
            return row.GetAttributeValue<string>("content") ?? "";
        }

        internal static Guid Save(IOrganizationService service, string solution, Guid id,
            string name, string original, string content)
        {
            var row = new Entity("webresource") { ["content"] = content };
            if (id == Guid.Empty)
            {
                row["name"] = name;
                row["displayname"] = name;
                row["webresourcetype"] = new OptionSetValue(3);
                var create = new CreateRequest { Target = row };
                create["SolutionUniqueName"] = solution;
                return ((CreateResponse)service.Execute(create)).id;
            }
            CheckCurrent(service, id, original);
            row.Id = id;
            service.Update(row);
            return id;
        }

        private static void CheckCurrent(IOrganizationService service, Guid id, string original)
        {
            if (Read(service, id) != original)
                throw new InvalidOperationException("The server copy changed. Export your draft and reopen the script.");
        }

        internal static void Publish(IOrganizationService service, Guid id, string original)
        {
            CheckCurrent(service, id, original);
            var request = new OrganizationRequest("PublishXml");
            request["ParameterXml"] = "<importexportxml><webresources><webresource>" + id.ToString("B") +
                "</webresource></webresources></importexportxml>";
            service.Execute(request);
        }
    }
}
