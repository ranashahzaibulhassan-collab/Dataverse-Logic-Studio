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
        ExportMetadata("SmallImageBase64", DiyalIcons.Small),
        ExportMetadata("BigImageBase64", DiyalIcons.Big),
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

#if !LOCAL_DIYAL_ICONS
    internal static class DiyalIcons
    {
        public const string Small = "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";
        public const string Big = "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";
    }
#endif
}
