using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Text;

namespace NotNet.Common
{
    /// <summary>
    /// Simplified GeneratedData for Roslyn-based code generation
    /// Uses strings instead of StringData to avoid Reflector dependencies
    /// </summary>
    public class GeneratedData
    {
        public GeneratedData()
        {
            mFiles = new Dictionary<string, string>();
        }

        public string this[string fileType]
        {
            get
            {
                if (mFiles.ContainsKey(fileType))
                {
                    return mFiles[fileType];
                }
                return string.Empty;
            }
            set
            {
                mFiles[fileType] = value;
            }
        }

        public IDictionary<string, string> Files
        {
            get
            {
                return mFiles;
            }
        }

        public void AddFile(string fileType, string data)
        {
            mFiles.Add(fileType, data);
        }

        public void Append(string fileType, string data)
        {
            if (mFiles.ContainsKey(fileType))
            {
                mFiles[fileType] = mFiles[fileType] + data;
            }
            else
            {
                mFiles[fileType] = data;
            }
        }

        public void Append(GeneratedData data)
        {
            foreach (var kvp in data.Files)
            {
                Append(kvp.Key, kvp.Value);
            }
        }

        private IDictionary<string, string> mFiles;
    }
}
