/*
    NotNet - Copyright (c) 2007 Olivier Nallet & (c) 2010-2025 dreamraster

    Permission is hereby granted, free of charge, to any person obtaining a copy of this software and associated documentation files (the "Software"),
    to deal in the Software without restriction, including without limitation the rights to use, copy, modify, merge, publish, distribute, sublicense,
    and/or sell copies of the Software, and to permit persons to whom the Software is furnished to do so, subject to the following conditions:

    The above copyright notice and this permission notice shall be included in all copies or substantial portions of the Software.

    THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY,
    FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT. IN NO EVENT SHALL THE AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM,
    DAMAGES OR OTHER LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM, OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE
    OR OTHER DEALINGS IN THE SOFTWARE.
*/

using System;
using System.Text;

namespace NotNet.Common
{
    /// <summary>
    /// StringData is a string builder wrapper that provides Append and AppendSameLine methods
    /// for code generation. It can be used like a StringBuilder but with additional functionality.
    /// </summary>
    public class StringData
    {
        private StringBuilder mBuilder;
        private bool mSameLine;
        private int mIndentation = 0;
        private object mEmbeddedType = null;
        private LocalType mLocalType = null;

        public int Indentation
        {
            get { return mIndentation; }
            set { mIndentation = value; }
        }

        public object EmbeddedType
        {
            get { return mEmbeddedType; }
            set { mEmbeddedType = value; }
        }

        public LocalType LocalType
        {
            get { return mLocalType; }
            set { mLocalType = value; }
        }

        public StringData()
        {
            mBuilder = new StringBuilder();
            mSameLine = false;
        }

        public StringData(string initialText)
        {
            mBuilder = new StringBuilder(initialText);
            mSameLine = false;
        }

        public StringData(StringData other)
        {
            if (other != null)
            {
                mBuilder = new StringBuilder(other.mBuilder.ToString());
            }
            else
            {
                mBuilder = new StringBuilder();
            }
            mSameLine = false;
        }

        public void Append(string text)
        {
            if (text != null)
            {
                mBuilder.Append(text);
            }
            mSameLine = false;
        }

        public void AppendSameLine(string text)
        {
            if (text != null)
            {
                mBuilder.Append(text);
            }
            mSameLine = true;
        }

        public override string ToString()
        {
            return mBuilder.ToString();
        }

        public static implicit operator string(StringData data)
        {
            if (data == null)
            {
                return null;
            }
            return data.ToString();
        }

        public string Text
        {
            get
            {
                return mBuilder.ToString();
            }
        }

        public int Length
        {
            get
            {
                return mBuilder.Length;
            }
        }

        public void Clear()
        {
            mBuilder.Clear();
            mSameLine = false;
        }

        public void Replace(string text)
        {
            mBuilder.Clear();
            if (text != null)
            {
                mBuilder.Append(text);
            }
            mSameLine = false;
        }
    }
}
