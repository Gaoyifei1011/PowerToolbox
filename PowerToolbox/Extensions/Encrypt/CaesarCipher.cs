namespace PowerToolbox.Extensions.Encrypt
{
    /// <summary>
    /// 凯撒密码对称加密实现
    /// </summary>
    internal static class CaesarCipher
    {
        /// <summary>
        /// 加密
        /// </summary>
        internal static string CaesarEncrypt(string input, int offset)
        {
            if (string.IsNullOrEmpty(input))
            {
                return default;
            }

            // 先将负数和超过一圈的偏移归一化，避免加法溢出和 C# 负余数落入标点区。
            int shift = ((offset % 26) + 26) % 26;
            char[] charArray = input.ToCharArray();
            for (int i = 0; i < charArray.Length; i++)
            {
                char c = charArray[i];
                // 这里只定义了 26 个英文字符。中文、重音字母等必须原样保留，否则解密不可逆。
                if ((c >= 'A' && c <= 'Z') || (c >= 'a' && c <= 'z'))
                {
                    char offsetBase = char.IsUpper(c) ? 'A' : 'a';
                    charArray[i] = (char)((((c + shift) - offsetBase) % 26) + offsetBase);
                }
            }
            return new(charArray);
        }

        /// <summary>
        /// 解密
        /// </summary>
        internal static string CaesarDecrypt(string input, int offset)
        {
            if (string.IsNullOrEmpty(input))
            {
                return default;
            }

            return CaesarEncrypt(input, 26 - (offset % 26));
        }
    }
}
