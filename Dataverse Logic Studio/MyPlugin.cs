using System;
using System.Collections.Generic;
using System.ComponentModel.Composition;
using System.IO;
using System.Linq;
using System.Reflection;
using XrmToolBox.Extensibility;
using XrmToolBox.Extensibility.Interfaces;

namespace Dataverse_Logic_Studio
{
    [Export(typeof(IXrmToolBoxPlugin)),
        ExportMetadata("Name", "Dataverse Logic Studio"),
        ExportMetadata("Description", "Explore Dataverse table metadata, search columns, and save proposed schema changes as local drafts."),
        ExportMetadata("SmallImageBase64", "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"),
        ExportMetadata("BigImageBase64", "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"),
        ExportMetadata("BackgroundColor", "MidnightBlue"),
        ExportMetadata("PrimaryFontColor", "White"),
        ExportMetadata("SecondaryFontColor", "LightCyan")]
    public class MyPlugin : PluginBase
    {
        public override IXrmToolBoxPluginControl GetControl()
        {
            return new MyPluginControl();
        }

        /// <summary>
        /// Constructor 
        /// </summary>
        public MyPlugin()
        {
            // If you have external assemblies that you need to load, uncomment the following to 
            // hook into the event that will fire when an Assembly fails to resolve
            // AppDomain.CurrentDomain.AssemblyResolve += new ResolveEventHandler(AssemblyResolveEventHandler);
        }

        /// <summary>
        /// Event fired by CLR when an assembly reference fails to load
        /// Assumes that related assemblies will be loaded from a subfolder named the same as the Plugin
        /// For example, a folder named Sample.XrmToolBox.MyPlugin 
        /// </summary>
        /// <param name="sender"></param>
        /// <param name="args"></param>
        /// <returns></returns>
        private Assembly AssemblyResolveEventHandler(object sender, ResolveEventArgs args)
        {
            Assembly loadAssembly = null;
            Assembly currAssembly = Assembly.GetExecutingAssembly();

            // base name of the assembly that failed to resolve
            var argName = args.Name.Substring(0, args.Name.IndexOf(","));

            // check to see if the failing assembly is one that we reference.
            List<AssemblyName> refAssemblies = currAssembly.GetReferencedAssemblies().ToList();
            var refAssembly = refAssemblies.Where(a => a.Name == argName).FirstOrDefault();

            // if the current unresolved assembly is referenced by our plugin, attempt to load
            if (refAssembly != null)
            {
                // load from the path to this plugin assembly, not host executable
                string dir = Path.GetDirectoryName(currAssembly.Location).ToLower();
                string folder = Path.GetFileNameWithoutExtension(currAssembly.Location);
                dir = Path.Combine(dir, folder);

                var assmbPath = Path.Combine(dir, $"{argName}.dll");

                if (File.Exists(assmbPath))
                {
                    loadAssembly = Assembly.LoadFrom(assmbPath);
                }
                else
                {
                    throw new FileNotFoundException($"Unable to locate dependency: {assmbPath}");
                }
            }

            return loadAssembly;
        }
    }
}