using System;
using System.Collections.Generic;

namespace DemoApp.CodeInput;

/// <summary>
/// The demo's words in its two languages, its own under <see cref="KeyPrefix"/>; the framework's and the code field's are the tables
/// they ship, so the missing-word report in Development names only a real gap (DemoWordsCoverageTests). The samples and the
/// languages', encodings' and line endings' names stay as written.
/// </summary>
internal static class CodeInputDemoWords
{
    /// <summary>What every key of the demo starts with; every other string is content (<c>KeyPrefixes</c>).</summary>
    public const string KeyPrefix = "code-demo.";

    private static readonly Dictionary<string, string> English = new(StringComparer.Ordinal)
    {
        ["code-demo.title"] = "{page} · NE.Standard.UI.CodeInput",
        ["code-demo.editor.title"] = "Editor",
        ["code-demo.editor.description"] = "A field from NE.Standard.UI.CodeInput. Tab indents, Enter keeps the indentation, Ctrl+F finds and Ctrl+H replaces, Ctrl+U/Ctrl+Shift+U change case, and Ctrl+Space opens completions (a JSON file adds a few .NET names, in every language).",
        ["code-demo.editor.line-numbers"] = "Line numbers",
        ["code-demo.editor.wrap-lines"] = "Wrap lines",
        ["code-demo.editor.scroll-fade"] = "Scroll fade",
        ["code-demo.editor.read-only"] = "Read-only",
        ["code-demo.editor.search"] = "Search",
        ["code-demo.editor.multi-caret"] = "Multi-caret",
        ["code-demo.editor.status-bar"] = "Status bar",
        ["code-demo.editor.completions"] = "Completions",
        ["code-demo.editor.appearance"] = "Style",
        ["code-demo.editor.reset-sample"] = "Reset sample",
        ["code-demo.editor.clear"] = "Clear snippet",
        ["code-demo.editor.snippet"] = "Snippet",
        ["code-demo.editor.placeholder"] = "Type some code…",
        ["code-demo.editor.status"] = "On the server ({file}): {lines}, {characters}, {encoding}, {ending}.",
        ["code-demo.editor.lines.one"] = "{count} line",
        ["code-demo.editor.lines.other"] = "{count} lines",
        ["code-demo.editor.characters.one"] = "{count} character",
        ["code-demo.editor.characters.other"] = "{count} characters",
        ["code-demo.editor.saved"] = "Saved at {time} — {status}",

        ["code-demo.appearance.ghost"] = "Ghost",
        ["code-demo.appearance.filled"] = "Filled",
        ["code-demo.appearance.outline"] = "Outline",
        ["code-demo.appearance.underline"] = "Underline",

        ["code-demo.markdown.title"] = "Markdown",
        ["code-demo.markdown.description"] = "A code field in Markdown and a MarkdownDisplay bound to the same text; neither knows about the other. Paste or drop a picture into the text: it uploads, and the page answers with where it keeps it.",
        ["code-demo.markdown.document"] = "Document",
        ["code-demo.markdown.document.help"] = "Select words with the mouse: the bar over them makes them bold, italic, struck through, code or a link, or their lines a heading or a list, and takes it off again. Ctrl+B, Ctrl+I and Ctrl+K do the same, and Alt+F10 takes the keyboard to the bar.",
        ["code-demo.markdown.stream"] = "Stream a reply",
        ["code-demo.markdown.stream.tooltip"] = "Writes a follow-up a word at a time, as a model answers: words selected meanwhile in the blocks already written stay selected.",
        ["code-demo.markdown.line-breaks"] = "Keep line breaks",
        ["code-demo.markdown.line-breaks.help"] = "Draws a single line break as one, as a chat does, rather than as a space.",
        ["code-demo.markdown.no-picture"] = "Only a PNG, JPEG, GIF or WebP picture can be added.",

        ["code-demo.snippets.title"] = "Form fields & snippets",
        ["code-demo.snippets.description"] = "Compact CodeInput fields embedded inside configuration forms with server payload validation, alongside read-only copyable CLI and Dark-theme code blocks.",
        ["code-demo.snippets.webhook"] = "Webhook JSON payload",
        ["code-demo.snippets.webhook.required"] = "A JSON template is required.",
        ["code-demo.snippets.env"] = "Environment variables (.env)",
        ["code-demo.snippets.validate"] = "Validate & save payload",
        ["code-demo.snippets.reset"] = "Restore defaults",
        ["code-demo.snippets.status.ready"] = "Edit the JSON template and validate it on the server, or press Ctrl+Space for completions.",
        ["code-demo.snippets.status.valid"] = "Valid JSON object with {keys} top-level keys saved.",
        ["code-demo.snippets.status.invalid"] = "Invalid JSON: {reason}",
        ["code-demo.snippets.install"] = "Read-only CLI install command",
        ["code-demo.snippets.dark"] = "Dark-theme C# service registration",

        ["code-demo.code"] = "Code",
        ["code-demo.copy"] = "Copy"
    };

    // Chinese has one plural form, so a plural key has only its ".other".
    private static readonly Dictionary<string, string> Chinese = new(StringComparer.Ordinal)
    {
        ["code-demo.title"] = "{page} · NE.Standard.UI.CodeInput",
        ["code-demo.editor.title"] = "编辑器",
        ["code-demo.editor.description"] = "来自 NE.Standard.UI.CodeInput 的字段。Tab 缩进，Enter 保持缩进，Ctrl+F 查找，Ctrl+H 替换，Ctrl+U/Ctrl+Shift+U 转换大小写，Ctrl+Space 打开补全（一个 JSON 文件在每种语言中添加几个 .NET 名称）。",
        ["code-demo.editor.line-numbers"] = "行号",
        ["code-demo.editor.wrap-lines"] = "自动换行",
        ["code-demo.editor.scroll-fade"] = "滚动渐隐",
        ["code-demo.editor.read-only"] = "只读",
        ["code-demo.editor.search"] = "搜索",
        ["code-demo.editor.multi-caret"] = "多光标",
        ["code-demo.editor.status-bar"] = "状态栏",
        ["code-demo.editor.completions"] = "自动补全",
        ["code-demo.editor.appearance"] = "外观",
        ["code-demo.editor.reset-sample"] = "重置示例",
        ["code-demo.editor.clear"] = "清空代码",
        ["code-demo.editor.snippet"] = "代码片段",
        ["code-demo.editor.placeholder"] = "输入一些代码…",
        ["code-demo.editor.status"] = "服务器上（{file}）：{lines}，{characters}，{encoding}，{ending}。",
        ["code-demo.editor.lines.other"] = "{count} 行",
        ["code-demo.editor.characters.other"] = "{count} 个字符",
        ["code-demo.editor.saved"] = "{time} 已保存 — {status}",

        ["code-demo.appearance.ghost"] = "幽灵",
        ["code-demo.appearance.filled"] = "填充",
        ["code-demo.appearance.outline"] = "描边",
        ["code-demo.appearance.underline"] = "下划线",

        ["code-demo.markdown.title"] = "Markdown",
        ["code-demo.markdown.description"] = "一个 Markdown 代码字段和一个绑定到同一文本的 MarkdownDisplay；两者互不知晓。将图片粘贴或拖放到文本中：它会上传，页面会回复保存它的地址。",
        ["code-demo.markdown.document"] = "文档",
        ["code-demo.markdown.document.help"] = "用鼠标选中文字：上方的格式栏可将其设为粗体、斜体、删除线、代码或链接，或把所在行设为标题或列表，再按一次即可取消。Ctrl+B、Ctrl+I 和 Ctrl+K 效果相同，Alt+F10 可用键盘进入格式栏。",
        ["code-demo.markdown.stream"] = "流式回复",
        ["code-demo.markdown.stream.tooltip"] = "像模型作答那样逐词写入一段后续：其间在已写完的段落中选中的文字会保持选中。",
        ["code-demo.markdown.line-breaks"] = "保留换行",
        ["code-demo.markdown.line-breaks.help"] = "像聊天那样把单个换行显示为换行，而不是空格。",
        ["code-demo.markdown.no-picture"] = "只能添加 PNG、JPEG、GIF 或 WebP 图片。",

        ["code-demo.snippets.title"] = "表单字段与代码段",
        ["code-demo.snippets.description"] = "嵌入在配置表单中的紧凑型 CodeInput 字段（带服务端负载校验），以及只读可复制的 CLI 与深色主题代码块。",
        ["code-demo.snippets.webhook"] = "Webhook JSON 负载",
        ["code-demo.snippets.webhook.required"] = "必须填写 JSON 模板。",
        ["code-demo.snippets.env"] = "环境变量 (.env)",
        ["code-demo.snippets.validate"] = "校验并保存负载",
        ["code-demo.snippets.reset"] = "恢复默认",
        ["code-demo.snippets.status.ready"] = "编辑 JSON 模板并在服务端校验，或按 Ctrl+Space 打开补全。",
        ["code-demo.snippets.status.valid"] = "包含 {keys} 个顶层键的有效 JSON 对象已保存。",
        ["code-demo.snippets.status.invalid"] = "JSON 无效：{reason}",
        ["code-demo.snippets.install"] = "只读 CLI 安装命令",
        ["code-demo.snippets.dark"] = "深色主题 C# 服务注册",

        ["code-demo.code"] = "代码",
        ["code-demo.copy"] = "复制"
    };

    public static IReadOnlyDictionary<string, IReadOnlyDictionary<string, string>> Build()
        => new Dictionary<string, IReadOnlyDictionary<string, string>>(StringComparer.Ordinal)
        {
            ["en"] = English,
            ["zh-Hans"] = Chinese
        };
}
