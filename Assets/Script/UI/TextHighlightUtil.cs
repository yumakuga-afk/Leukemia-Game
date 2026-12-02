// ============ UI/TextHighlightUtil.cs ============
using System.Text.RegularExpressions;
using UnityEngine;

/// <summary>
/// 统一文本高亮格式化工具。
/// 支持 Markdown 风格 `==重要信息==` 与标签风格 `<hl>重要信息</hl>`，
/// 自动转换为 TextMesh Pro 支持的富文本标签（颜色与加粗）。
/// </summary>
public static class TextHighlightUtil
{
    public static string Format(string input, Color defaultColor)
    {
        if (string.IsNullOrEmpty(input)) return "";

        string defaultHex = ColorUtility.ToHtmlStringRGB(defaultColor);

        // 1. 支持指定颜色的标签: <hl color=#RRGGBB>文本</hl> 或 <hl color=red>文本</hl>
        input = Regex.Replace(input, @"<hl\s+color=(#?[0-9a-zA-Z]+)>(.*?)</hl>", match =>
        {
            string colorVal = match.Groups[1].Value;
            if (!colorVal.StartsWith("#") && ColorUtility.TryParseHtmlString(colorVal, out var parsed))
                colorVal = "#" + ColorUtility.ToHtmlStringRGB(parsed);
            else if (!colorVal.StartsWith("#"))
                colorVal = "#" + colorVal;

            return $"<color={colorVal}><b>{match.Groups[2].Value}</b></color>";
        }, RegexOptions.Singleline);

        // 2. 支持默认样式的标签: <hl>文本</hl>
        input = Regex.Replace(input, @"<hl>(.*?)</hl>", $"<color=#{defaultHex}><b>$1</b></color>", RegexOptions.Singleline);

        // 3. 支持 Markdown 语法: ==文本==
        input = Regex.Replace(input, @"==(.*?)==", $"<color=#{defaultHex}><b>$1</b></color>", RegexOptions.Singleline);

        return input;
    }
}
