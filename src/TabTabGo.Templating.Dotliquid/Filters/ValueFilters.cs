using System;
using System.IO;
using System.Xml.XPath;
using DotLiquid;
using Microsoft.Extensions.Configuration;


namespace TabTabGo.Templating.Liquid.Filters
{
    public static partial class ValueFilters
    {
        public static string AppSetting(string key)
        {
            if (string.IsNullOrEmpty(key))
            {
                return key;
            }
            // Only values the host put into TemplatingOptions.AppSettings are visible to templates (S-1): no file I/O,
            // no file watcher, no access to connection strings or secrets.
            return RenderScope.CurrentOptions.AppSettings.TryGetValue(key, out var value) ? value ?? string.Empty : string.Empty;
        }

        public static string FullPath(string input)
        {
            string? root = Path.GetFullPath(".");

            var fileSystem = (object?)RenderScope.Current?.FileSystem ?? Template.FileSystem;
            var rootProperty = fileSystem.GetType().GetProperty("Root");
            if (rootProperty != null)
            {
                root = (string?)rootProperty.GetValue(fileSystem);
            }
  

            // A host file system can report a null Root. 8.0.5 then returned nil for an empty input, which renders like "" (the
            // return type stays string, as on v10), and failed in Path.Combine for any other input, which is kept.
            if (string.IsNullOrEmpty(input))
            {
                return root ?? string.Empty;
            }

            var rootedPath = Path.Combine(root ?? throw new ArgumentNullException("path1"), input);
            return Path.GetFullPath(rootedPath);
        }

        public static bool Contains(string input, string value)
        {
            return string.IsNullOrWhiteSpace(input) ? false : input.Contains(value);
        }

        public static string? ToString(object input)
        {
            if (input == null)
            {
                return null;
            }

            return input.ToString();
        }

        public static object? Select(Hash input, string property)
        {
            if (string.IsNullOrEmpty(property))
            {
                return null;
            }

            return input == null || !input.ContainsKey(property) ? null : input[property];
        }

        public static string? XPathSelect(string xmlInput, string xPath)
        {
            if (string.IsNullOrEmpty(xmlInput))
            {
                return xmlInput;
            }

            XPathNavigator nav = SafeXml.Parse(xmlInput).CreateNavigator();

            var node = nav.SelectSingleNode(xPath);

            return node == null ? null : node.Value;
        }
    }
}
