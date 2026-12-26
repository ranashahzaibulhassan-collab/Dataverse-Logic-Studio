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
        ExportMetadata("BigImageBase64", "iVBORw0KGgoAAAANSUhEUgAAAFAAAABQCAYAAACOEfKtAAAPmUlEQVR42u2ce3RV1Z3HP3ufm5ub5CYkkGAk5KHljaAGeRUQqYXBQfFRBnVQmNHROu24xk5nrO2i09raVletj2o71rGO2hFHVAQtKIKgPOUtEROSECQR8k5u3vd59p4/zs0lN4TkhlxN0HzXylpZ5+7X+Z7fa//2OT9BBEg+6Gr/Nwm4BJgKTAIygRQgJpJxBiBMwAWUA0eAfUAeUA/QkJvS4wCiux+DxAkgC7gRWIwQk5EyGTBQCrTubxL6BiFASgCFUk1oXQCsB14HigHVHZFdEthB4oYCK4DvIuVolJK63oUuLUOVfo6urgGvhx6ewwCGhhg7Ii0VmTkSkZOFSEsFw9AoVQa8APwJqICuJfKMO+9AXi7wK6ScTyBgqKJjmB/uQH2ch66qBp8PlOpvBqIDIcBuR6QOQ06aiDF3NnLieLDbNUp9BPwE+BDQnUkMI7ADedcATyDlGF1eQWDtX1HbdqAbmqwelsh/9aA0aAVOJ8aMqdi+cz3iohxQqhz4EbCKTiodIrATec8ixEh16DD+5/+CLjluPSVxvqpqL6E1aI3IGIFt+a0Ys2aCEC7gPuAlOK3OohN5ucArCDHG3LGLwJ/+B11X99WVuJ6gFCQ6iVm+DOOa+SBEBZZP2AQWiR2ZGYpl88aoQ4cHyQPr3lta8b/4Mua2nSDEhcCvsaISq0kH6VuBlPN1eaWltl938tohBLS0EHhpFepYCUh5BXAvQe7aGcoB7iYQMAJr37Zs3iB5pyEluqIKc/UacHtAiGXAZUCIwBuQcpwqOobatuPr4yx6Aykx9x/CPHS4XZVvAYvAIcBilML8sD1UGSTwDAjA7UZt/dCKga1oJVMCExFikq53oT7OO383FV8GpETlF6LLK0DKi4HpEpiKlCm6tAxdXT1o+7qDEOjGRlRxCQgRD8ySWFkVQ5V9Dl5ffy9x4CMQQJ8obd/GXiKBTJSyEgNflb3tFwxdUwumCZAhgRS0Bo+3v9d13kB7vO3CNkRy/iZDBwJsgx6jjxgksI8YJLCPGCSwjxgksI8YJLCPGCSwjxgksI8YJLCPGCSwj7B92RMqpVDq9OsgQggMo/+f47muKyICTVOhe3gHxjo2lkh59oys1ppxo7O5OPtCtLb61NY3cjCvGNWPmaC+rKtHAqUULJg3nZzM9DAStQbTNPF4fTQ1t1Fb30hFVR2V1fW43R6klIhORwNaa25fuoB/+97NmAETwzB4f9t+lt75czz9mIvsy7oiIFBy9/LrWDR/5lknD5gKj8dLvauJI0c/Y907O3h74y7qXE0YnTLchpRIIZAx1tQ2m9FvxEVjXX22gUIIYmwGMc54Ep3xZGem8zfzpnHzDd9i5W/+zMHDhcgOJKqgFAcCJjabgWme30nccyLQVIrWVjdag80mccTGhhlcm83g6iunMCI9lbt+8Fv2HirACKr0y69v4qMD+WilEVJQU9uAzx84w8YK0b0tPVtbrXXwDzQaNCBAIBBSIKN84nhOBJadrOL79z+Oq6GZuLhYMjOGM292LtcumEnq0CGhduPHZPPrlXdx2z0PUV3rQgjBqYoaGptaab8zb9DGJCUmhEmq2+3B5w+cMbcQAqczDkNaKiYAt8eLx+vHZkgSE+MZlpJESnISic44YmJsBPwmrsZmKqrqqK5x4TfNM0zLl0qgx+Pj8KclVNe4EMJyKK+t+4A33srlsYf+hdEXjwy1nT19MksWz+Xp595ECM09/3A9312xmICpsBmSbbvzuPeBJ1j5w+XMm3U5pmkZ8VfWbOax/1odJl1KKS7OHsHTj9xH6rAhaA0+n58fPfgM+UWl/OKBO5ieO57haSk4E+Kx221IKVFK4fH6qKp2sWNPHn/+3/UczCvqVsq/UALBMrqGcdrTaq15d8tekh99kWcf+3fiHLGA5cWvXzibl17dSFNzG8lDnIxITw2Nc0FaMl6vj4LCE3z/jhtDpkCI+axa8z4VVXUhtVNKM2fmZObNvjwkrZ/kH6fkRDlJiQn87bdnkJkxvMv1OmLtJCc5GTsqk6vnTOGf/+N3bNl+MEzqzwVRjWANQ7Lpg318kn887PrY0VlkXJiG0srS3E4QUvLulr0UFJeG9Zk789KwOMzhsLPgqqlhN71h80dUVNchpUBrTWNTCwcOF7J2w3b+snojr6zZzI49n9Dc0hbqk5OVzo/vu42hyUk9xrc9Iao7ESEEjU2tFBSVMi13fOh6UmICF6SlcKTgeJf9pBCUV9aydv12Lhl3EQAxNoMbF81h7Ybt+PwBlFLkZGYwfcqEUD9XQzPrN+0GDW63lyeffZ29BwsoPn6S5hY3AdNEAHGOWG669kqe+NW9JDrjAZhy6VgunTSK97cd6JNjifoeSilFQ1NL2DWbzSAuLrbbflrD2g3bqaiqC12bPX0yE8ddhGla26xZ0yeRcWFa6Pc9B/L5pOA4hmFQU9fA7//7DXbtPUJzi5tEZzwZ6alkjbyA1GFDOPxpCacqakN9E+IdjBuV1aVG9AZR3wsLIYiPc4STaip8Pn+3/aQUFBSX8d7Wfay4ZSEAqcOGcO2CmRw4XEhsbLv6tttDxbp3d9LS6sZmGCilyBwxnMULZ3HlNy/loqwLSUqMJ8ZmA2GFL8NTk8PmHJqS1Od3gaJKoNaa+HhHmBcGaGlzU1vX2K3XE0Lg9/tZvW4r37luLs6EOAAWLZjJH59fS0pyItOmnDYLn5VVsnX7QaSwvOxll4zi97/5V6bmjo9YJW2G7PO7VFEl0DQV0y4fx+WTRoVdL/28kpMVNd0mGsDaNu45kM9H+/P59twpAIwfk8Os6ZMYkuQko4P33vzhfkpPViEExMU5+MkPbg+zj62tbnbvz+d4aTl+fwC7PYbrF85ieFrPXx99KQS2R/xghRdaa8aPyWblD1cwJMkZ1va9rftwNTT3+N6hEILG5lZWr9vCvNmXYRgG9hgby5bMx2YYIQlubfPw9rs7CZgmUghyMtOZccXEsLU9+sdXefyZ1Xg8PpTSDBuaxIwrJgwMAg1DkpKciGkq7HYbw1NTmD1jEncsWxTyou0oPFbGqjc2o7WOSF2klGz6YD8FRaVcMv5iABbMmxpm7A8fOca+jwsxgkFy8hAnCfGn7a7X52fXviM0N7cRE2PDVIrcyWPIzkyPKnnnTGDWyAv4v+d+jhkwiY2NCW6dEs8ISuvqG3nwty9QVPJ5aEfQI4HBkObNDdtDBDpi7WFt3n5vF66GZivoFoLmFjcejy9kNx2xdm6+4VucKKukpdXN5Anf4BcP3ElSMITpdwIdsXYmjMnutk3JiXJ+9vDzvLl+e6+jfQ2s3bCDO5ctCtu1AFRU1bFxy96Q95RCcKKsgoN5RZakBrHi5oVcPSeXllYPmRlp2GwGbW7PGRFCXxHVONDj8VF8/CRPPbeGJf/4n7z21gdnNopAjw0pORoMaTpj2+7DFB8/GUoGCCFobmnjkadWUXLi1OkxDEl2ZjoTx+WgNfzuD69SVHLy7JOeozvuUQK10ry/7QB19U1hKqixMtJut4/GphYqa+r5rLSCwuIyTlXWopQ6Q/KEEGzfnRdUZ42UguKSkwSslxXD0B7SLFl8VUg1ff4A697Zicfrw2acTnhKKdm55xOW3fMQd99+HdNyx5HoTMDt8VJQVMpLqzeyfXceCEFB4QmUtubOyy9BCIEQgp17jxAbaw+tu7C4rMt1ncF78kHXIeAy/1PPYL7zHhhdZ2Itj9vxMenQ9fb8GwJkBOci4ftPEdbe+kljmooJY3PY+NqjpA8fCkBe/nGu+/sHqKqp7zKmVEphMwxSkhOJj3Pg9flwNbTg8fp6PCAK3UPoYZ8lJ2mayGlXYF95P9hs1RHbwDMHE2e53vM43fWJj4/FZhgkxDu4c9kiLugQdvx1404qq+vP+oCklCitqa1vROvGEAmRnK5Z6+rVrQD9cKzZHewxNh768T8x44oJJDrjyclMD5FdcuIUr67dQijF/AWQcS4YUAQKKRg3OovcyWPCrjc0tfDwky9TeOzzPufvoo0BRaDWUF3roryyloBp4vX4KSwp44VX3uWd9/dEJYMcbQwoAv3+AD968BkcjljQGq8/gKuhGbfbOyDeXugKA4pArTVVNa6QN+yNE+gv9I5ApcFmIAwRWSIyqHE6oKzvKiJQwYgcQDDUETE2a45oVF4R1v1pvwkyclMROYFaEz9tLClL5yITHJHXixECf0U99S++h6+sOipfgorYGFKWXknC9HHWt33RqF0jBNrrp/Htj2je+nH0CRQOO6l3XYPzyskQ6DlC79ATDIFqbKX6yTf7nAHWpiJu7EjSvrcYIyk+uoV/DIk9M422Q8cwXT2n33pFIAET/8latNcfHDjShQu024e/oo5IYrgeRxMCs6mNQLXL0oSo6G8QSuM7VYv2+SNeZ8QE6oBJ9R/eonXPUaQzrlcqHKhuoHV/EYgoOAMp8JVWcer+53CMz+qVvephoWivj7aDxahWT8SmJnIJFAKzronGd/b2/qELgZAyqh9ze46W4c4v7ftAnZcazDFGit55YSEQxsB4HQ0poyLQfV4GVgm4QZwbTAk0tBffGkRkEHZ7e2mEJgmcQkpE6rDBah2RInVoe960UgKfAkpmjRyUwkhgGMiszHYJ/FQC+1CqUWRnWVKoohhXfdWgNSIxETF6FGjtBXZLIA+tj4q0VOSkiVb9vEF0DaUQY0YhMzNAq1KCBNYB6zEMjLmzwek8/+uiflGw2zGumgMOB2g2A5+1R1JvoNQJOXE8xoypgwR2BVNZ5UGnTgGt64FXANVO4FHgRex2q+xlxojBGjIdoTViaDK2pTdBohO0fh3YAyA71AN9FqV2iYtysC2/tb1hfy+9/6E12O3Yblli+QiljgKPA/7OFSzLgZUodcqYNZOY5csgIeHrLYnt5P3djRgL54MQDcDPsDQW6LoI7W3Ak2g91Ny2k8BLq9AVVVbc83WKs01lqe0tSyzyYmLa0PqnwJOAGVaEthOJMkjiIwiRro6VYK5eg7n/oFW9UfYuW3FeQWtL4+x25KSJ2JbeZKmtEA1o/UvgacDXZRnkTiQK4GrgYaTMxe0W5qHDqK3brPp5jY0QCES4qvMEhmEFyWNGYVw1x/K2iU5QqhD4KbCGDpJ3VgI7kAhWtdp7EeI2hEjH50OXV6CKjqFPlKFratHe87tomYiJgdRhyOxMxOhgkOxwgNauoLd9jKDNi6gUfBdEGsBk4FbgGqT8BkLEoZRVAu58dzJCgs1oP5zyolUZmk1YVcv3EvS2Z+0eyRwdbOMIYAbwzSCpI7BqsA6o8+VewASagEqspMouYDdQShfq2hX+HwFObJ2rnpLfAAAAAElFTkSuQmCC"),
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