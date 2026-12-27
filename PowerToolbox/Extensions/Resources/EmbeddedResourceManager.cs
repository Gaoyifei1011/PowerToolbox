using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Resources;

namespace PowerToolbox.Extensions.Resources
{
    /// <summary>
    /// 支持主程序集多语言资源的 ResourceManager
    /// </summary>
    internal sealed class EmbeddedResourceManager(string baseName, Assembly assembly) : ResourceManager(baseName, assembly)
    {
        private readonly Assembly assembly = assembly;
        private readonly string baseName = baseName;
        private readonly Dictionary<string, ResourceSet> resourceSetDict = [];
        private readonly object syncRoot = new();

        protected override ResourceSet InternalGetResourceSet(CultureInfo culture, bool createIfNotExists, bool tryParents)
        {
            lock (syncRoot)
            {
                while (true)
                {
                    // 每轮必须从当前文化重新生成键。以 zh-CN 为例，找不到精确匹配时需要继续
                    // 检查 zh-Hans、zh 和无区域资源，不能始终重复查找最初的 zh-cn。
                    string cultureName = culture.Name.ToLowerInvariant();
                    if (resourceSetDict.TryGetValue(cultureName, out ResourceSet resourceSet))
                    {
                        return resourceSet;
                    }

                    if (createIfNotExists)
                    {
                        string resourceName = string.IsNullOrEmpty(cultureName) ? baseName + ".resources" : baseName + "." + cultureName + ".resources";
                        if (assembly.GetManifestResourceStream(resourceName) is Stream stream)
                        {
                            // 构造 ResourceSet 会读取资源集合，解析异常时也必须释放原始清单流。
                            using (stream)
                            {
                                resourceSet = new ResourceSet(stream);
                            }
                            resourceSetDict[cultureName] = resourceSet;
                            return resourceSet;
                        }
                    }

                    if (!tryParents || Equals(culture, CultureInfo.InvariantCulture))
                    {
                        return null;
                    }

                    culture = culture.Parent;
                }
            }
        }
    }
}
