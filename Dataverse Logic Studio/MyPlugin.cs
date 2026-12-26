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

    internal static class DiyalIcons
    {
        public const string Small =
            "iVBORw0KGgoAAAANSUhEUgAAACAAAAAgCAYAAABzenr0AAAJRElEQVRYw6WXeWxc1RXGf/fN" +
            "m83jGdtje7wvcWxnj5uQNE0gDcQQCARQ1FatkEoRQkBbVUjlH6BqSmnVUMSiVkJUgZawJqUt" +
            "hJJFJWDikBARp1lKEme1HW/jZWY8Hs+MZ3v39o8344TEjir1SqORnu6955zvfOc75wrfqk0K" +
            "QCmFLa+AfF89VocbpQyUNFCK/2sJAUKzIISFdGKC6EgPqfg4QggAdKUkoHAV1+AsqmRybJDx" +
            "gU5kJoW6nnWlQAEC818T13FCoOk2HJ5SPJXNTI4NEgv2AQJdGRlcJbU4PD7Guo+RScURQruO" +
            "XdMpZ4UX39oWhK4x8skJ4gOBKWPXnAEMI0N0pJtEeJjC2kUoKYkFetGtznzyvBWEuo9hpCZB" +
            "CJQyZozYUV5EWes3KL99GXl1JYCg/NYlDO09yvDeo0wOBM39MyCSSUYZu3Qc76wlpGIhRNP3" +
            "3lGpiSDR0Z7pvc8ZLivEt3YJFeuX46r3ITQxxQ8hzH2TfUH8/zpiOuIPzoyIUuSX1mNzFyPm" +
            "3/9PFTh3CCM9mU3o1wlkKy7Ad3MLFXetIL+hfMqwEJAai6Kkwl7snvqmlCLeO4p/TwcjbcdI" +
            "DI1h8uzKuxUWq5OS5pUmB4xUnKvprpTC6nUz+5E7KV93A0LXUIZ5T3o8zmj7CQZ2HEBlDCrv" +
            "XoVv7RLsJW5QAle9j8ZH76RgYR1nX/o7CX/oGiSMVBxlZNCVTKNkZvqcp630bf+SWNcAFXeu" +
            "xOb1EPjiJAPvtzPRPYJ13lzQLJzfsovBnQepuvcmfDcvwUim8H98mMlPL+Ia00lgoNRVqVCg" +
            "ZBrdJNe1pFNS4iiup7hpPeGOAwQOvolmzxDtC2KdM5eCR+7B1tQAQpC62EN8337OvryDvh3t" +
            "OKWTmkAVtxRs5D+OQ4zG+9CmqyylTB1QUmaL5YolJSiFrbAM3w0bSQR6CXW2obnSOJYuxto4" +
            "C2w6ANaGOuwTLdDTT01/KTd4W6kqa0AXGiKiTEETV2uKQCl5JQJXc0CCktnPGk5fPRXF9xP3" +
            "nyO89wDjHUdxrF4JFgup9i8o7zZY6ryX+up5WDUrUoFUufK99n4QJgIoiZLT1L00suwFlCQd" +
            "GUN3FZJfPR+nbzbR3uMEt32EOya5Jb+V5uKlOHUnGSUJp4K49AJ0TUchswhMIwomAnJ6Dlzh" +
            "tTIyBI68j2bPo2DuzdiLKiloWkEyOkzzpSQt3hsxlGIkMcSJ8OeEkkPcVfUgVk1nJo5NOaBQ" +
            "MyJADgEhMJJRIl1fkhjtprL1J1jdXkAgECgglplg9+BWBuIXKHfWI3J1r2ZGQKFyCFxLQqWy" +
            "DggQFp3CBbeCUqSjAWQmndUViVISAWRUmoQRo9rVxDJvKzbNcWW9TRO+yKUgh8BVJFGKZHiA" +
            "RLAXR3EN+bWLcPoaiPvPYbHnmduVysYBds3BGt9Gql1N5OumMgYTQ4zEL4Eypums4nIZzpSj" +
            "+FAnvXt+S+GctRTNacVWUIp71pLLAanL0TksLuYWLAUgkgrxVbCdY8FPGEsOZZNxLQoqR8Jp" +
            "OZBdqfEhRjq2MX7hIN4Ft1PY9G10pycLrpyScE1APBOlM/QF/x7dw1C8G4VEMHNr5+s6MJWx" +
            "K0GaijQR7ML/+RZCZz6jZPHdFDauQqAQKNIyzflwB4eHP6IvehpDZtCElj1/+W4pzaak5Vq1" +
            "UugmkQzIdjOrrk8NOYZhkM4YaEIghMBqhUp7iMTJN+i90A6ajj+W4YMLz3E+3EFaJhCYhq+e" +
            "KSwWjdoaH1IqBvyjSKkAia6UAimRUjKrroJfP/EghQVuUIpwJMqRY2d5b0cbA0MBlrU08cYr" +
            "v+C9D9rYtPk1NIuFCAKZbZNmSZqEy01rQhMoqaitKmf7a5s41dnNjx9/AZklpoYyETCMDHMa" +
            "q7ln/Y3U15SRSCZZ2tLM5k0P8/unH8XtshOZiPL62zv5ZN9hvIVu7FYLSmbQgCJPHoUeJw67" +
            "TlW5l+aGSmqrSrFaBEYmTX1NGXNm1zAyGiKRTExJvckBaYA0mNtYg1XXef2dnbz48jYWzZ/N" +
            "u689wx2tK1gwp46VyxdxR+sK/MMBnnnyId7cvoctW3fwreULeel3j/Hp/iMkk2k2bliDzapj" +
            "s1nZ+9lhnvrNn2hqqMJq1Tl9pguZSaPppkpqKouAboF5zXVIKTl9pgsjk+bMuW66evpxOGwU" +
            "F7lZvXIxtTVldHf3U1JcwI0rFuJ0WHnoh3cze1YVbe0dHDl6imdf3MrTz77KwOAI9313HfOa" +
            "apnTWEMikeTchUvkUDfLEIkyDPLdeTQ31hIai9DV3Yc0MpR4S6mtLicQCBOLxWlsqKa3b4iT" +
            "p8/TebabxoYabrlpCRvuuIm3tu+mr9/Pzx75Pi0Lm1EomhpqSCSTgGRecz0jo2P09flN8ZYG" +
            "INGEsKCUga+4gNrqcgb9o8RiMZoba3jq8Qdobqzlw137mJycpLKilLPnewgEQxw5dppZdZU8" +
            "8fMHCIXCvLr1Hzz26A/40X0beHv7TjY//2dSqTSD/lFSyRQN9ZV0XxogEAwhMKVfCAu6EBpY" +
            "bNTXllNU5CEvz8Hf3noOX4mXYm8BH3zUxubnX2XN6mXku/I41XmBdCrJ0WOnyM/PY/nS+Tyx" +
            "6Q9c7Oql3OfFquvMn9fA8qULqCgv5dDhExR68vD5itn98QHi8RiaEGi6EyE09GRkGFdJPROR" +
            "CG+88yEiKxiBYJijx0+z/+BRwuMRxsMR/vLm++z/vAMlDXou9ROLxjl7vodt7+0inUryx1fe" +
            "JpVKUejJ59CXx0kmE3y2/zATE1He/etOdu7ehzIMpFC4i+tIRoYRntrbVMm8tQyf2EV6chyE" +
            "BkohsxJr0bSpiVYpha7rrGtdxXc2rmP9utU8/NNf8eGuNnSLBSkluq6jlCJjmAIG5tvgcjNS" +
            "6E4PZYvvItDZhpYMDzLR/xWlC27D6sgHmUYgsWhg0XIt15j6Oew6G9avoaK8hCd/+QJ7Pm7H" +
            "IkzlE0JhZNJII4MmVLYB5ZTWMKdgu4vS+bcx0f8VyfAgwu6ZrxQKT3UL7qqFRAdPERu9iJGM" +
            "T9vHhRDY7TaklCSSKYQQzPwszR3SsNjzcJXOJr9yARMDJ4n0nzC10+aeq3JDg91TQWHDN7F7" +
            "ypBGBmWkr/9C/h+WEAJhsaJZdJKRYcJdh0lG/GaqEfwXcYTP4Lt49rMAAAAASUVORK5CYII=";
        public const string Big =
            "iVBORw0KGgoAAAANSUhEUgAAAFAAAABQCAYAAACOEfKtAAAe5UlEQVR42t2dd3Rc133nP/dN" +
            "H2CAGfRKECCJQrB3UayiumRZliXZjuTE9m4ce3NOHB97nc3G3jjOceI4dtYn8Ukkl7isiyzb" +
            "smVFogppiRIpsYm9AEQn+gzKYPq8mffu/vEGMxg0ggQlx7k6o0O+ct/9fe/v/sr3d9+jKLn1" +
            "ryULaFJKBAKzPReHp4ycgkrseSVYHC6EYlpIF//pmtQ1EtEgsYCX8Fg/0fEhkrEQEokQYkF9" +
            "mJHz4yelRCgKTk857qqV5JbUopitJKJB1PA40YlhtEQMpP67xuP6mlAwWexYHC5yCqvJr1qJ" +
            "nlQJebvw910i6h9C6vo1gTTD7AAauErsecUULd+Cq3QZ8dAYo12nCPt6UCMT6MlE6sIFKfF/" +
            "wiZACBSzBaszn5ziGvIrGqmpbCI43MFI+3FiAR8gmAtHUXzL52eRXiKECc+S1ZQ03koiGsTX" +
            "dpSQtxs9GU8/+L9USymCYraRW7KU4hXbsDhceFuOMH71PFJqhtzT2ixL2OikdOUuPNWrGOk4" +
            "wWjHSZJqFCGUTCfyndc6qRtCCUV5l1AU6EmVif4Wwr4eCpdtoqx5D7a8IoYvvZ5RniwApy4/" +
            "KVEsNirW3E5uSR19p54nMNBqdC0E79ZSlbqOUBRyl5ehWMyE2gbQE0mE6d0BUgiBpkbxXn6D" +
            "2ISXirV3YTJbGTj3CnoinrX6pmigBMVEadMuckvq6D35LCFvV0rreJc0LgVcbRll92ykZO8a" +
            "FIuZkcOXGHj+OMEr/cik9i5qJEz0X0ZLxKje9F5Km3YxeOEg6JnlbMqp2vFFAx+dgqXrKFqx" +
            "jYHTzxMcagOh8E5bOgmgGx48Z2kJ1Y/uZNnH76Zwaz0mpw2T3UJeQwVFt67EUV5AYjyIOhZE" +
            "atq7Y4qFQA2PkQj7KWnaiRYPEx0fSHtns5QSpI49v4TSxp2Mth9jYqAlJZ3+zi5aXYIQOJcU" +
            "U3bXRkr3rcdR7iY1pAzIEizuHCof2ELRjpX4Xr/A4PPHCbUPGEAqAkMj3rnRTgy0pDGKjPYS" +
            "m/AaoZCzYvsXEYLyVbeDYmLg7ItILflOwmYgIiWOqmKqH9nJ8j+5j+Jbm7C47POHkxJMDiv5" +
            "TVUU3boSe6mH+NikRurvuDbGJoZxlddjzy0kMHgFpMTkqNj2RaenktLmPQydP5ClnjcdNz0F" +
            "XGUhVQ/tYPkn7qN4ZzOWPIcB3EIVSILJaSN/ZTVF25uxl7hRxwKo46FU8PvOAKgnVTQ1RnH9" +
            "LYS83SSifswAniWriQdHCQ23IxA33WHIVH+O8gJKb99A2V2bcC4pQgiB1G/wccZcYC10Uf3w" +
            "rZTsXs3wq2cZfOE44c5BpC4Rys1FUiAIDbcTD47iWbKayFgvZos9l9zSZYx2HEdTYzfVwxlx" +
            "HNjLPJTu20D5PZtx1hQvDri5gCzKY8mjOynZswbvwTMM7j9OqGvIOKmIm+YMNTWGv/c8hcu2" +
            "YLHnYnZ4KjFZbIS8nYBMa8vihDKkspV4KN23nvJ7t5CztBShXB9w6QhqIWl2CkhbcT5LPrSb" +
            "kr1rGT54msH9xwn3DCN1HW6KckhC3k5KGnfi8FRizilaQiIaQA2NZUZyo003JsBWnE/p3vWU" +
            "37eV3GXlGeAWyDcIBaSmE2gdQFeT5DVWo1hNSO06gCx1U/PYXkpuW8fwgVMMvnicSM+wQY4I" +
            "hcWopBoaIxENkFO0BLPDXUY8OJJJU25YAyW2onyK96yj/N6tuJaXI0zK9QOnS0IdQww89xbD" +
            "vz2NnkhSdOsqKh/YTl7TEhSL6bo00lHuYemH91G6bz3DB04x9PIJwj3eRdkPPRknHhzB4S7D" +
            "bHHmEx0fWBB1M7/0gvw1dVQ/sgvnkiK4XuCkJNzjY/CFYwy9fJLY0Fg6Sh58/i1GjlygeOca" +
            "Kh/YjquxGsWsLKh/qQMCHFUFVD64HS2uEv3pQfR44oZFlVKSiEzg8FRgVkwWkmrEeJK4cRsh" +
            "pcT76ilC7X2U3b2Fsjs34SgvSGvC7MgZGEUHxhh88RiDLxwn2u9LT0h6zQqFxESIgd8cZuTw" +
            "OYr3rKPyPdtx1VemtXzO/hVIBKKMHLlA/7NHCFzqRk9oiwt1pE5SjaCYLJhBgK4h55X02k0I" +
            "BcVkI9Q1QMcTzzL04nHK791K6R2bcJR5smnDFHCxYT9Dr5xk8D/eItwznPaY6DrCYsWyvB5h" +
            "MaO2tiFjMVAU1PEAfc8cwvf6GUr2rKfiPdtxLa/IBjIFXDIUY/ToZfp//QbjZzvQ4nHslhx0" +
            "IUjKRWggMp0PZ9gYKUHcIIAShMVKyaZHiI12E+g+Saijj/Z/HWBw/zEq7ruF0ts3Yi91g4D4" +
            "SBDvwVP0P3eEUEe/EbMJAeigmLGuWIFz1w5sa1cboF1uJXLoDdSWK8h4HKEoqCMT9P78VXyH" +
            "TlNy20Yq7t9uOCyTIBlWGTueAu50G8loDKvZwfK8DazK28Lh0RfwxnszRMl1y5shYMzG32U6" +
            "9LhhBJHY3OXk1W7GVbOR8dbXCPWfJ9R+lbZvDjC4/ygV99+CYrUw8NybBFqvIjWDWRFSB5MZ" +
            "S+0yA7h1a1BynZPdYlu/GmtjPfGLl4i89gZqWzuoKkJRiPn8XH3qAN5XT1F252Zc9dUMvXyC" +
            "sZMtJCNRTCYrNbmNbPTsYVlOM7rUeHN0v1H3uFF5ZSbcM2eO6iBv1DDIdKdCCJwly7AXLCE8" +
            "eJnx1leJDF8h2NrNlY4+EGIKJWUMwlJbg2PXTuwb1qHk5RqHp9o1HYTdhn3Temwrm4ifu0Dk" +
            "tddROzogqSGEQmx4jO7/9xKK2YSWSCAUhTJnDRvcu2nI3YDT7ERKiMkoGcN8owqTGZx5KgA3" +
            "uoTllMGkSikIkwVX9RqcpSsIXj2Dv/U1YmM9SF0DRUFKHXNFOTn7bsO+cT1KvmsmcNPmCAnC" +
            "Yce+bRPWVSsNIA8cJNHdY/gcKdGSCQpspax172BV3lZcZrchsswa8CJNVkZe8+SBxTmR2e+V" +
            "EhSLA/fyW8ipaCbQdQx/2+uoE0MACKsVJT8PYbNlQFrAoxBT7rXbkFJHInGZ3TTnb2Nd/k4K" +
            "rCVzdJmxXzeadU3FKrOEpQRxg6VJybzgSwlmZx4FzXfgql6Hv+0NJjrfQu1ox//Ek1ibmnDu" +
            "2Y2tuQlhs86thQqQSKK2tBN+9RDx8xfQImGcFhf1rg1s9Oyl1F6FQJl7LiaXyKLkzXIiMtPh" +
            "IsIYeS31SZ225BVTvOF9uJZuwt/6KoGet4mdOoXa0oKtuRnn3t1YGxoQNksGSAVIaqhtnURe" +
            "O0TszFm0UBCr2cGK/E1sLNhHtWM5JmFiIZZNSolER8jFeOFpS5hFxoELNsoSQGAvXELptsfJ" +
            "q93KeMtBQn3niZ44TvzSRWyrV+Pcuwdr/QojZGnrJnLoELFTp9GCE5gUK0tdzWwq2Edd7iqs" +
            "ihVdXo9LWKwTmXMJL9KJXM/tEoQwkVPeiKO4jlDfecZbDhAZbiP61lvEL1zAtnYtwmolfvo0" +
            "Sf84imKi3FnHhoLbaHRtxGF2ostpDmJhA74JToQUgNJYfvImhDEwT2VijhNSgjBZyVu6EWd5" +
            "I8Huk4y3/JbY2FWiR46k7hUUOipY595Ns3s7eZZ85DzAXbs6Ykz4jTsRPeVIpi7hm+TWZ5Mm" +
            "3HsBkDjLGxFmy5xAmqw5uBt2k1u1lrHLBxi7uB90jbWe3dxSdB+elGedDzgdncHoVUbjg6zM" +
            "34IiTLM/bLHyZpawnHHwRuZEzgGiAOIj3YxffIWc6jXkN+7GUVwLiml2zCVYct3k1W5ivOUA" +
            "6JKGvI0U2krQ5tU4iS8+yDn/ES5NHKfMXkNT/pbZumdyzS0mE5nsLRNIL8h/zdfhPPcKgZ6I" +
            "Eew6QWTgMrk1G8hv2ImtoCrFuswi5WRoJPWU15wdOIAx1csF/1tcChwnkBhFl/NvT5OL1cAp" +
            "WJkzf59WjL3O7q6pvUIghIKuhglceZ1I33ly6zaTX78Li6vomgOdrYWSE5z3v8WFibcYV70p" +
            "UBUE15LjxmVlUtbUsNIauFg6a+H3GlxWMuJn/PxLSC1J8ZZH5xno7P0qAi5OHOMN368x6mXX" +
            "4QBTwfSiMpEsDZyckRtlGY39GfOcn+x/SuCaWroyqc7f8TzmIaknUhSimHaXntpRe41+b9iJ" +
            "ZIrYShqAqZTW9f7Q59QWCTjKG3CUrkiBNg3ouaRMsTvXzHCynmX8V2SroD5vPcpcfN/U3P+G" +
            "f0ZXmVRukU5kTkElOMpWUH7bJwl1n2Liyhuo4/0LXPLZg53RJrcqpi7ItxTSnL+VVe5bcFuK" +
            "5pHmZjmRSUJ1kblw+v45tQlM9lzyG3eRU72GYMcxAu1vok4Mzv/Ma3j3yZzWZS6gKW8zq923" +
            "UmgrRSDmxzwt6+IVJu2FF0tnST1JIjiCvah29lRgUuVz3HjW3EVuzXomrryBYrbO2+9cgkoJ" +
            "DlMO6zy7We/ZRYm9Ms3CzBXyCAHBxBhxzSBVF0dnpeTJpndu3AvriSgDh7+Fe7gVT+PtWN1l" +
            "WcBNB9KSX0LRxvcZOz7nHOnckyqBZvc2LMJ6TRZGERBKBLg4fphTI68wHh9ILZZFxr0SzGke" +
            "eRFx4GRLhkcZOf0Mga6jeJruwL1iF5Ycz+wYSEAoKFbHXKNMLZO5x2RTHPPCoAiIJaNcmTjB" +
            "Sd9+BsJt6OhTQp7FASiZdCLpMOQmbMEREPf3M3z0h0y0H6ag+R7y6rZituVcv4W4QVulCEjo" +
            "Ku0T5znhe4Hu4HmSuoqS3nG7iHiXFFaplZtVE7kpG4tImUCpE/VeYWC0i4m2QxSuvo/c6nUo" +
            "ZuuCgMxkNwunyYQAXWr0BNs46XueNv9J4lrEqFkjbpp8MwnVxSbXswmfglJqSUK9p4kMteCq" +
            "2UjB6vvJKWuYm0yY3tMCxjRJJgxHrnLK9yIXxw4TSU6k8hOR8po3r83MRCYD6UU4kfklFOjJ" +
            "KP621wn1nSV/2Q4KVt2DvbBmdjIBspbvXOKL1P/GY8OcGTnAudHfMhH3Gnn3Yu3cvAjOkgsv" +
            "tiayMBwVtFiA0QvPE+w5jrthH56mO7Dml84q61yhVTokUf1cGDvEKd9LjER7AYlASdund6xN" +
            "X8JpT/wuvUgjhEANevGefIpAxxEKmu8mv343Fqc7G69ZJlUREE1GaB0/yknvfxieVeqptO3d" +
            "ehkosybMU7XvphnZhcEISGJjPQwe+Tb+tkMUrr6fvLptmOzO1DWTSbtEEaBqKp2B05wYfo6e" +
            "gOFZb7qDWBB+GfMyxYnoiBuuiVw3bmj6lPhO1wkPXCLqaye3dS1F6x5EsTrTtlmXGt2BFo4N" +
            "/Yo2/wlULWLwfmLSQdwE8FJ7S/Up4xKAoigzFFuSYWMWVJWTEjTt2vtrhRAoipifDdYhN8dB" +
            "3dIKTKld9LqUdPUMEgiGCXQfJzx0CUdhLXoyjkDnzf6nGY31E0qMp2K5lEQ3UemkDp78XGqq" +
            "y9KsXlLT6ejqJxqNZ4fI06ty2dTUdPAkHreLu27bgt1uzZ4JKUloGtFonIlAGO/IOAODI4z5" +
            "g+i6jmmWTd2aprFj6yqe/KfPYDabEQImAmH+4ONf4u2zVzApCno8TKj/HEIYue3V4HkmueZ3" +
            "ytFpmsYD92zn77/wcYNjVAR9Az4e/sj/obt3iKyX3qZQWtesiWiaxqqmWv75K3+G02GfBWBD" +
            "7ZPJJKFIjL5+L68ePs1PfvEKF1u6EWL6y8qSVU1LKSzITx/x+sYZ8o5lZQlT3w59R0OSVFMU" +
            "weqVdeS5ctLHJgIhxsYnZuF2ZgTSzO1EpKR+WdWs4BmCgsmkYDJZsdmsFHryWLtqOQ/eu5O/" +
            "/sp3eea5Q1lKYzWbWdmwNKuPrquDjI1NpHdY/S6a026lYVl11rG2jj5C4UgKhqyll/5j2gtL" +
            "5KwsmqIImuprpmEqUVWDTjeZFMxm0wy7t3RJGV/70p8SCIZ46eBxFJMRnykKvHTwGJev9CB1" +
            "HUVROHuxnXh8Fmp/Hn5xzmtT1JxMLTE55bRQUgH2tH6lrlPgdlFTXZZ1/FJrN8lEEpPZNO3x" +
            "s3jhWW2glDgcNhqWL8k63Nvv5S//5t8YnwjisNuoqS7jjr1b2LtjPXa7LX1dcZGbz/zpBzlx" +
            "6jLj/iBCCJLJJD9/9rdZIOhST9nDjGSapqHPWkGXmE2mGW9UJRJJdF3HarXgynHgcuWQ47Rj" +
            "tVrQdUkkGmN0bAL/RBBdk4Z3nXy+rlNVWUxxkTt9TFUTtLb1ZEqg03CZGUhLHabtVtKlTqFn" +
            "5sxcab/K8y+/SSyWentbSn741H7+5CMP8oX/+ZEsEDeua2Tz+kb2HziKELB1YzOf+9TjhtYC" +
            "kWicv/mH77Jnxwbuu3M7Wkorf/bMAX789EvZgkqdqooSvvi//jvFRW6klJgUhZd+e4zv/fh5" +
            "PvbYfezcvo7qyhIK3Hk4HDbMZjNSSmJxlSHvKG8eO88PfvoCFy93piZMIKXOiroqcnMy1NqY" +
            "P0BXz4DxJu0MAPWpgfRURLO5N13Xqa4ooWTKzAC0tvegqipm86RwgkgkyhPfe4Zbt67m3ju3" +
            "p6912G2sX1PP/gNvIXXJ5vWN3HvHLenzV/uGCIcjmBTBvt2bMgKMTfCzZ17JisuklDzy3r18" +
            "6P23p7V13B/ka//yY0qLPXzqkx+gomyuGjOUlxayfnU9d+zZzB9/6iscP3UJkyJQhGGmpq6A" +
            "/gEfw97RlAOczklmtFKZekBO/+k6K5ZVkZPjzLr9UksXmqZlXasICIUiHDpyetaBKyln0zTN" +
            "gXRfHcQ3Ms7ZC22EwtH08RXLqnDlOtF1o0Spazo1VaU8/oG7swR96plXOHTkFMvrKin05BGJ" +
            "xui+OsjbZ1o4cuwcb59pwesbz3IC9cuX8Mn/9j6sFpPxaprNQsOKbDvf1tFLMBRmkvqf+pu2" +
            "hCcz4ZlOxHAgS7PCkFA4ypX2q6lrM9dP9jI65k9vNp9sJpMCUpLjtFM/zdNdab9KNBajo6uP" +
            "gUEf9Sl7W1leQllJAWNjfuMdECQfeN8+muozE9DR1c+3vvcrkskkFrOJb/zbUxw6fIrO7n4m" +
            "AmGSSQ2TWaGmuoy//atPcOdtW9P3rmlejic/l2HvGJ58D7VLyrPGdflKNwlVneFAJrGa/FOq" +
            "Ljx77dM+y8z4Rsa52jeYTqOm/5wO2wyPPO4PoGlJigrzWVI1zdO1dKFrOiOj41xq7Uof97hd" +
            "1C2tQNd1dE2jtqacxx69O31e13W+88Nf03KlC4vZxMsHj/KFLz/BK68eo2/ASyKZwGw2wt+O" +
            "zj5eO/x21nMtZrMRtOsaleXFlJYUps8lkklarnRlv/4xaz18eio3Rc11KSlwu6itqch6cM/V" +
            "QUZH/QgxM5VSFFheV5U9W1LS3tlLMqmxpKqUokJ3+lw0Fqe1rRuQxGNxTp9t4cH7dhsCWsw0" +
            "1dfwmxckIPjgQ3ektRPg+NsX+cnTLxpj1TTMNgt7Nm9g1/YNrGyspbS4AIfDhqIoSCkpKS7I" +
            "GtdEIEgkGkVKyfLaSvJcGTPl94fo7OozVt4csfFky1Tlpi/J9MxkP7i1rZtIJDrjOzK6Likq" +
            "crPjlnVZ14+OTXDmbCsCSf2yJTid9qxzPVcHUm93SU6fayUWU42UEWhqqMWkCOpqK/mDRzLa" +
            "F43G+ea3nmbIO2I4gIY6/uqzH+POfdtw5Wbb67laV88AoVAERUBjw9Isbz8w5GNwaMTwwHPt" +
            "wctU5eTke6ZImR0bLa+rwpWbk3XrpZZOkskkZrOhvJN0upSSD7zvdtY0r8i6/q3j52ht68Zi" +
            "MdHUUJt1rrdvCK9vDCEMnu9Kew9D3hGWLjG0fsWyavJcTj70/juzNHv/K0fY//JhBFBbU8GT" +
            "3/hLNm9sTp8Ph6O0d/YyMuonqWk4HXa2bGzGZsvUoC+3dqGqKjabNcuuAnR09hIIBA3JZsXP" +
            "2OcjkZj1RAyzLdeoMk5BWxGGBihTvjsQicZobetOBfJGZSqZIg0eemAvn/3UH2KeYnRDoQjf" +
            "//FvCIfD5OQ4Z9jTK+09hMMRQCIEDA+PcKWtJw1gRVkxO7ev5wPvvzN9j29knG8++RShcARF" +
            "UfjIY+/JAq9vwMvnPv8NDh1+m0g0RiKRZPvWNfzyx19PA5hMalxu7UTXNdx5OdQtrcwa1+XW" +
            "LuKqislkmlUDJWC25aInYpjVoA+rqyjlFDLxjs1qmTEzvpFxunr6mQx7HA47tTWVfOjhu/jo" +
            "h99LgSc/6/qf/Hw/B149hhCCwoI8aqZ5ukstnSQSiTTokWiU0+dauHOfEScWePL43J//EbVT" +
            "BPzJ0/s5dvI8ihC4ch3s3L4+q88Drx7ll88eSE28QbTu27M1a2lPBIJ0dvaClJSXFVFeVpw+" +
            "p2kGuMYnAmbPJYUQWF1FqEEf5rC3g7zqtSgWG7oaMxCWkvz8XGprs2cmx2nnLz79EVQ1QY7T" +
            "QXVVGU0NtZQUF8zwvPtfPszff+27xONxpC6pqijNMuTxuErrlS6mBqVS1zl15jKJRBKLxYzd" +
            "bmPzhox2tbZ18+3v/xItmUQIgcNuw+N2ZT23vKwIj9vFuD+A3Wblgfv28NHHH8i6ZmDQx8CQ" +
            "D5DULa0kPy93CrhhOjp753YggGK1Y3dXEug9iznYf56iptuw5ZUS8XUau0h1ncryYspLi7Nu" +
            "LCr08LEPP8h8LZFI8stnD/D5L/0LA0NeTIpCUurUL6/OTpXGA3R1pzxdmsKCy62d+EbGqSjP" +
            "framaTz577+graMHU8qzxqIx/P5g1nV7d23mR9/5Mq1tPSytqWDHLeuzKCqAjq4+/P4AImWm" +
            "ppqdoWEf/YPDWeOa2qTUseWVYs0tJNh/HnNosAVNjZBfvY7IcDtSEei6zrK6qqyZuVZT1QQX" +
            "L7fz3R/8iqd++SLBYDgtqCJgZUNdlpb29Q8x7B1FIUMVKQIGBry0d16dAeCbR8/ws1/sTxXt" +
            "ZUpbgjy3/xBbNq1Ke1GrxcLte7dx+95tJJMaLx04wupV9VnxZ0trJ/G4itVqnuHYOifBnfKc" +
            "rKbr5FevQ1MjhAZbMKuhESa6T1LYsBvv+RfQ1ChCSEqLCxgaHkHTs6l8qUuSSY1YXCUYCuP1" +
            "jtLWcZWjx89y7MR5I39UDGp/cheT1WqhsNCNb2SMZFLDbDZx6sxlgsHQ5H6zdP+hUIgz51rY" +
            "devG9LFwOMo/P/ETfL6xVGaQyQS+8/1fUFSQz2MfvJ+iQjeKoqCqCbp6+vn3Hz7D60dO8a//" +
            "9/OYTcZk6rrk9NnLSF0jx5GLKzeHYe8omq5jNim8ffoi8Xg8K6yZon6YbE4KG3Yz0X0SNTSC" +
            "sHnWSldFM40P/R2dL3+d0dbXEYoJjzsPlysnW42lMStJTSeRSBCLq8RicVQ1gZ5iRmarhyiK" +
            "oKK8xGBppAQh8PsDjIyOM5P0k3z9K5/jf/zxB9NHnvr5C3ziz75ETFVn7IWWUmI2m2hqqKOx" +
            "oQ6nw8awb4wLF9vo6x/CZrNRXlaU9Rm/Yd8okUgMi9lMRUUJFksmnxgd9eOfCDAbGSl1jcKG" +
            "XdTd+RlanvnfBAcuIuyedRJFYfndn8NeUM3lX/wFWiyUKpXMzQ5PEpPG7oBrVPOkQUVNnQsh" +
            "hPE9GSnRtNQWYQG37dnGD7/9d5SWGKzK4JCPhx/7NCfePp8KK2brX6KlSIdUPIaiKOksZLoc" +
            "RplBpCp+2RmVmKsoJiUmey5ND/8DsbFe2l/8Kuh6ig/UkvQf+ykrH/1Hyjc8RO+RHyAELPgz" +
            "KAug4RUxOxOck+Pg/nv24HHnUVVZxkPvvSMNnq7rPPmdn/H26QtGBW+e55jmWHIC5gRkrnHN" +
            "fI4RUJdveAibq5iO/V9FakmEUDDLVOwX8XXQe+T71Oz+BGFvB2NXDi3qMygLabquU11Zyle/" +
            "/NmsZH6yPfvcQZ74zlPpb9rc3C1C19GkTkH9bso3PkzPoSeI+DqMTETqU7+hKvCe34+zqJa6" +
            "Oz6NFg/h7z75jn5uU+o6lRWlM7x9IBDi2ecP8sW//SZj435jKf6OwJO6jnvpJuru+DS+iy/h" +
            "Pb+fqZV2YctfleUlTFYntbf/Oe7aLXS+/E+Mtb2eBvhmN13XWb2qgQffYzDMuq4zOjbO2XOt" +
            "nD57iWg0npVKvsvQAVCwwnAa/q5jdB34BpoaycJC2PKbs6ZWSonZ6mTJro9TvOpuBk8+zcDJ" +
            "n5OMTqQ+2nVzBUo7kSlNCFAU0+/mU9VSGkvTkU/Fpkco3/QovgsvcvX1b5FUIzPsqbDlrZQz" +
            "+5AoJjMlq++jasdHUYM++o/+CH/XcbR4OPXe2+R3S/8rtAxVb7Ll4K7dQuW2x7G6iuk7/D28" +
            "559H15KzOiNhdTXJuTpFSpzFdVRuexzPsu1Ex3sZvXwAf/fbxCcG0NQok29T/j42IYxvRJms" +
            "Dmz5FbiXbqSw6XYcnmrGO96k/+iPiPg6U6tuDmLB6mqcX3qpIxQTuWWNFK+6G3ftVky2HNSg" +
            "j+hYL2pwmGQsmPoHCX5PgBQCk8WO2e7CmleKw1ON1VWMFg/j7zqG78KLhIZajG/cXCMSEdbc" +
            "hgVt+ZbSeD3A6iomt3wledVrySldgTWvFMVk/b37JzGkrqFrKmpgmPBwG4HeM4QGL6MGfUaB" +
            "bepn7+dp/x9RlAoAafgLpAAAAABJRU5ErkJggg==";
    }
}

