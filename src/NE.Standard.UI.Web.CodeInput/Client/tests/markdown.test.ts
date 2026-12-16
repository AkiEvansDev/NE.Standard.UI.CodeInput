// The Markdown the display renders: each block and inline rule on a short document, and what a document cannot smuggle onto the page.

import assert from "node:assert/strict";
import { existsSync } from "node:fs";
import { dirname, resolve } from "node:path";
import test from "node:test";
import { fileURLToPath, pathToFileURL } from "node:url";

import type { PluginEngineContext } from "ne-standard-ui";

import { MarkdownDisplayEngine } from "../src/markdown-display-engine.ts";
import type { MarkdownPictureSources, MarkdownUrls } from "../src/markdown-render.ts";
import { NoMarkdownStyles, NoPictureSources, renderMarkdown } from "../src/markdown-render.ts";

// The framework's names as the plugin surface hands them over.
const names = { sourceLine: "data-ui-source-line", readOnlyClass: "ui-readonly", checkboxClass: "ui-checkbox", checkboxInputClass: "ui-checkbox__input", checkboxBoxClass: "ui-checkbox__box", smallInputClass: "ui-input--small" } as const;

// The framework's one address rule, as the plugin surface hands it over.
const here = dirname(fileURLToPath(import.meta.url));
const monorepoClient = resolve(here, "../../../../../../src/Platforms/Web/NE.Standard.UI.Web/Client/src");
const client = existsSync(monorepoClient) ? monorepoClient : resolve(here, "../../../../tests/framework-client");
const urls = await import(pathToFileURL(resolve(client, "rendering/url-safety.ts")).href) as MarkdownUrls;

/** A page at app.test whose display takes pictures from anywhere on its own site, so the framework's rule is what judges them. */
const WholeSite: MarkdownPictureSources = { base: "https://app.test/notes/page", sources: ["/"] };

/** The markup without the source lines, which one test below reads on its own. */
function html(source: string, pictures = WholeSite): string {
    return renderMarkdown(source, () => null, names, urls, NoMarkdownStyles, pictures).replace(/ data-ui-source-line="\d+"/g, "");
}

test("headings, paragraphs and rules", () => {
    assert.equal(html("# One #\n\nText\non two lines\n\n***\nSetext\n---"), "<h1>One</h1><p>Text\non two lines</p><hr><h2>Setext</h2>");
    assert.equal(html("#5 is not a heading"), "<p>#5 is not a heading</p>");
});

test("emphasis follows the delimiter rules", () => {
    assert.equal(html("*a* **b** ***c*** _d_ __e__"), "<p><em>a</em> <strong>b</strong> <em><strong>c</strong></em> <em>d</em> <strong>e</strong></p>");
    assert.equal(html("snake_case_name and 2*3*4"), "<p>snake_case_name and 2<em>3</em>4</p>");
    assert.equal(html("*a **b** c*"), "<p><em>a <strong>b</strong> c</em></p>");
    assert.equal(html("* not a list*"), "<ul><li>not a list*</li></ul>");
    assert.equal(html("a * b * c"), "<p>a * b * c</p>");
    assert.equal(html("~~gone~~ ~~~kept~~~"), "<p><del>gone</del> ~~~kept~~~</p>");
});

test("code spans, escapes, entities and breaks", () => {
    assert.equal(html("`a*b*` `` c`d `` \\*e\\* &amp; &copy; & x"), "<p><code>a*b*</code> <code>c`d</code> *e* &amp; &copy; &amp; x</p>");
    assert.equal(html("hard  \nbreak\\\nand soft\nbreak"), "<p>hard<br>break<br>and soft\nbreak</p>");
});

/** The markup of a display that draws a single line break as one (MarkdownDisplayComponent.LineBreaks). */
function asWritten(source: string): string {
    return renderMarkdown(source, () => null, names, urls, NoMarkdownStyles, WholeSite, true).replace(/ data-ui-source-line="\d+"/g, "");
}

test("with line breaks on, a single line break is drawn as one and a blank line still starts a paragraph", () => {
    assert.equal(asWritten("dsd\ndsd\ndsd"), "<p>dsd<br>dsd<br>dsd</p>");
    assert.equal(asWritten("one  \ntwo \nthree\\\nfour\n\nnext"), "<p>one<br>two<br>three<br>four</p><p>next</p>");
    assert.equal(asWritten("*a\nb* [c\nd](/x)"), "<p><em>a<br>b</em> <a href=\"/x\">c<br>d</a></p>");
    assert.equal(asWritten("> a\n> b\n\n- c\n  d\n- e"), "<blockquote><p>a<br>b</p></blockquote><ul><li>c<br>d</li><li>e</li></ul>");
    assert.equal(asWritten("Title\nmore\n==="), "<h1>Title<br>more</h1>");
});

test("with line breaks on, code, tables and a list's own lines stay as they are", () => {
    assert.equal(asWritten("`a\nb` x"), "<p><code>a b</code> x</p>");
    assert.equal(asWritten("```\na\nb\n```\n\n    c\n    d"), "<pre class=\"ui-markdown__code\"><code>a\nb</code></pre><pre class=\"ui-markdown__code\"><code>c\nd</code></pre>");
    assert.equal(asWritten("| a |\n|---|\n| 1 |\n| 2 |"), "<div class=\"ui-markdown__table\"><table><thead><tr><th>a</th></tr></thead><tbody><tr><td>1</td></tr><tr><td>2</td></tr></tbody></table></div>");
    assert.equal(asWritten("- a\n- b\n# h\ntext"), "<ul><li>a</li><li>b</li></ul><h1>h</h1><p>text</p>");
    assert.equal(asWritten("![a\nb](data:image/png;base64,AAA)"), "<p><img src=\"data:image/png;base64,AAA\" alt=\"a b\" loading=\"lazy\"></p>");
});

test("links and images, inline and by reference", () => {
    assert.equal(html("[a](/x \"T\") ![pic *b*](p.png)"), "<p><a href=\"/x\" title=\"T\">a</a> <img src=\"p.png\" alt=\"pic b\" loading=\"lazy\"></p>");
    assert.equal(html("[full][Ref] [Ref][] [ref]\n\n[ref]: https://ne.dev 'Title'"),
        "<p><a href=\"https://ne.dev\" title=\"Title\" target=\"_blank\" rel=\"noopener noreferrer\">full</a> " +
        "<a href=\"https://ne.dev\" title=\"Title\" target=\"_blank\" rel=\"noopener noreferrer\">Ref</a> " +
        "<a href=\"https://ne.dev\" title=\"Title\" target=\"_blank\" rel=\"noopener noreferrer\">ref</a></p>");
    assert.equal(html("[missing] [a [b](/c)](/d)"), "<p>[missing] [a <a href=\"/c\">b</a>](/d)</p>");
    assert.equal(html("<https://ne.dev> <me@ne.dev> see https://ne.dev/a_(b). www.ne.dev"),
        "<p><a href=\"https://ne.dev\" target=\"_blank\" rel=\"noopener noreferrer\">https://ne.dev</a> <a href=\"mailto:me@ne.dev\" target=\"_blank\" rel=\"noopener noreferrer\">me@ne.dev</a> " +
        "see <a href=\"https://ne.dev/a_(b)\" target=\"_blank\" rel=\"noopener noreferrer\">https://ne.dev/a_(b)</a>. " +
        "<a href=\"http://www.ne.dev\" target=\"_blank\" rel=\"noopener noreferrer\">www.ne.dev</a></p>");
});

test("inside a link a link is its words, its styles kept, and so is an address read as one", () => {
    const inside = renderMarkdown("**[docs](/docs)** and <https://ne.dev> or www.ne.dev ![p](p.png)", () => null, names, urls, NoMarkdownStyles, WholeSite, false, true);

    assert.equal(inside.replace(/ data-ui-source-line="\d+"/g, ""), "<p><strong>docs</strong> and https://ne.dev or www.ne.dev <img src=\"p.png\" alt=\"p\" loading=\"lazy\"></p>");
});

test("a display inside a link draws its links as words, and draws them again as links once it stands outside one", () => {
    let anchor: object | null = { tagName: "A" };
    let changed: ((roots: Iterable<HTMLElement>) => void) | undefined;
    const body = { innerHTML: "", children: [] as unknown[] };
    const root = {
        isConnected: true,
        getAttribute: (name: string) => name === "data-ui-markdown-source" ? "see [docs](/docs)" : null,
        hasAttribute: () => false,
        querySelector: () => body,
        closest: (selector: string) => selector === "a" ? anchor : null
    } as unknown as HTMLElement;
    const context = {
        names,
        urls,
        root: { querySelectorAll: () => [root] },
        observeComponents: (_root: unknown, _selector: string, _options: unknown, callback: (roots: Iterable<HTMLElement>) => void) => {
            changed = callback;
        }
    } as unknown as PluginEngineContext;
    const page = globalThis as { document?: unknown };
    const previous = page.document;

    page.document = { baseURI: "https://app.test/" };

    try {
        new MarkdownDisplayEngine(context);

        assert.equal(body.innerHTML.replace(/ data-ui-source-line="\d+"/g, ""), "<p>see docs</p>");

        anchor = null;
        changed?.([root]);

        assert.equal(body.innerHTML.replace(/ data-ui-source-line="\d+"/g, ""), "<p>see <a href=\"/docs\">docs</a></p>");
    }
    finally {
        page.document = previous;
    }
});

test("a document cannot put markup or script on the page", () => {
    assert.equal(html("<script>alert(1)</script> <b onclick=\"x\">"), "<p>&lt;script&gt;alert(1)&lt;/script&gt; &lt;b onclick=&quot;x&quot;&gt;</p>");
    assert.equal(html("[x](javascript:alert(1)) [y](<JAVA\tSCRIPT:alert(1)>) ![z](data:text/html,x)"), "<p>x y z</p>");
    assert.equal(html("[q](/a\"onmouseover=\"x)"), "<p><a href=\"/a&quot;onmouseover=&quot;x\">q</a></p>");
    assert.equal(html("![p](data:image/png;base64,AAA) [l](data:image/png;base64,AAA) [v](vbscript:x)"), "<p><img src=\"data:image/png;base64,AAA\" alt=\"p\" loading=\"lazy\"> l v</p>");
    assert.equal(html("![h](//evil.test/a.png) ![b](/\\evil.test/a.png) [h](//evil.test/a)"), "<p>h b <a href=\"//evil.test/a\" target=\"_blank\" rel=\"noopener noreferrer\">h</a></p>");
});

// One rule with the framework's: a picture beside the page or in a folder of it, a phone's link opening beside the page as a mail's.
test("a document's addresses are the framework's to judge", () => {
    assert.equal(html("![a](img/x.png) ![b](./x.png)"), "<p><img src=\"img/x.png\" alt=\"a\" loading=\"lazy\"> <img src=\"./x.png\" alt=\"b\" loading=\"lazy\"></p>");
    assert.equal(html("[call](tel:+100)"), "<p><a href=\"tel:+100\" target=\"_blank\" rel=\"noopener noreferrer\">call</a></p>");
});

/** Whether the picture a one-picture document names is drawn under the display's sources, rather than left as its words. */
function drawn(address: string, pictures: MarkdownPictureSources): boolean {
    return html(`![w](${address})`, pictures).includes("<img ");
}

// A picture is fetched as the reader, so another user's document must not call a tracker, or a route of this site, by one.
test("a picture is drawn only from an image data address and the framework's content route, unless the author names more", () => {
    const page: MarkdownPictureSources = { base: "https://app.test/notes/page", sources: [] };

    assert.equal(drawn("data:image/png;base64,AAA", page), true);
    assert.equal(drawn("/_ne/content/markdown/abc", page), true);
    assert.equal(drawn("../_ne/content/abc", page), true);
    assert.equal(drawn("https://app.test/_ne/content/abc", page), true);
    assert.equal(html("![a tracker](https://tracker.test/p.png)", page), "<p>a tracker</p>");
    assert.equal(drawn("/api/orders/delete?id=1", page), false);
    assert.equal(drawn("p.png", page), false);
    assert.equal(drawn("/_ne/content/../api/x", page), false);
    assert.equal(drawn("/_ne/content/%2e%2e/api/x", page), false);
    assert.equal(drawn("/_ne/contents/abc", page), false);
    assert.equal(drawn("https://other.test/_ne/content/abc", page), false);
});

test("an author's source takes a site, or a path a whole segment at a time, and nothing beside it", () => {
    const page: MarkdownPictureSources = { base: "https://app.test/notes/page", sources: ["https://cdn.test", "https://img.test/shared/", "/media"] };

    assert.equal(drawn("https://cdn.test/any/p.png", page), true);
    assert.equal(drawn("https://img.test/shared/p.png", page), true);
    assert.equal(drawn("/media/p.png", page), true);
    assert.equal(drawn("../media/p.png", page), true);
    assert.equal(drawn("http://cdn.test/p.png", page), false);
    assert.equal(drawn("https://cdn.test.evil/p.png", page), false);
    assert.equal(drawn("https://img.test/private/p.png", page), false);
    assert.equal(drawn("/media-private/p.png", page), false);
    assert.equal(drawn("/media/../api/x", page), false);
    assert.equal(drawn("https://elsewhere.test/media/p.png", page), false);
});

test("a picture's address is judged as the browser reads it: another host by its slashes, a scheme in any case, a dot segment however written", () => {
    const page: MarkdownPictureSources = { base: "https://app.test/notes/page", sources: ["/", "HTTPS://CDN.TEST", "https://img.test/shared/", "/media"] };

    // Under a source of the whole site, an address that starts with a slash and still names another host; two backslashes, written
    // escaped, read as the two slashes. A source's own host neither: the framework's rule takes no address without its scheme.
    assert.equal(drawn("//evil.test/p.png", page), false);
    assert.equal(drawn("\\\\\\\\evil.test/p.png", page), false);
    assert.equal(drawn("/\\evil.test/p.png", page), false);
    assert.equal(drawn("//cdn.test/p.png", page), false);
    assert.equal(drawn("HTTPS://CDN.test/p.png", page), true);
    assert.equal(drawn("https://cdn.test/p.png", page), true);
    assert.equal(drawn("Https://Img.Test/shared/p.png", page), true);
    assert.equal(drawn("/media/%2e%2e/api/x", { ...page, sources: ["/media"] }), false);
    assert.equal(drawn("/media/%2E%2E/api/x", { ...page, sources: ["/media"] }), false);
    assert.equal(drawn("/media/.%2e/api/x", { ...page, sources: ["/media"] }), false);
    assert.equal(drawn("https://img.test/shared/%2e%2e/private/p.png", page), false);
});

test("with no page to read an address against, a picture is drawn from an image data address alone", () => {
    assert.equal(drawn("data:image/png;base64,AAA", NoPictureSources), true);
    assert.equal(drawn("/_ne/content/abc", NoPictureSources), false);
    assert.equal(drawn("https://cdn.test/p.png", { base: "", sources: ["https://cdn.test"] }), false);
});

test("quotes carry lazy lines and nest", () => {
    assert.equal(html("> one\ntwo\n> > inner\n\nafter"), "<blockquote><p>one\ntwo</p><blockquote><p>inner</p></blockquote></blockquote><p>after</p>");
});

test("a lazy line carries on only an open paragraph, in a quote or a list item", () => {
    assert.equal(html("> a\nb"), "<blockquote><p>a\nb</p></blockquote>");
    assert.equal(html("> > a\nb"), "<blockquote><blockquote><p>a\nb</p></blockquote></blockquote>");
    assert.equal(html("> - a\nb"), "<blockquote><ul><li>a\nb</li></ul></blockquote>");
    assert.equal(html("> # h\nb"), "<blockquote><h1>h</h1></blockquote><p>b</p>");
    assert.equal(html("> ***\nb"), "<blockquote><hr></blockquote><p>b</p>");
    assert.equal(html("> a\n> ===\nb"), "<blockquote><h1>a</h1></blockquote><p>b</p>");
    assert.equal(html("- a\n  ```\n  x\n  ```\nb"), "<ul><li>a<pre class=\"ui-markdown__code\"><code>x</code></pre></li></ul><p>b</p>");
});

test("a fence inside a quote ends with its close or with the quote, never lazily", () => {
    assert.equal(html("> ```js\n> x\n> ```\ny"), "<blockquote><pre class=\"ui-markdown__code\" data-language=\"js\"><code>x</code></pre></blockquote><p>y</p>");
    assert.equal(html("> ```\n> *a*\n*b*"), "<blockquote><pre class=\"ui-markdown__code\"><code>*a*</code></pre></blockquote><p><em>b</em></p>");
    assert.equal(html("> > ```\n> > *a*\n> *b*"), "<blockquote><blockquote><pre class=\"ui-markdown__code\"><code>*a*</code></pre></blockquote><p><em>b</em></p></blockquote>");
});

test("lists: tight, loose, nested, ordered and tasks", () => {
    assert.equal(html("- a\n- b\n  - c\n\nx"), "<ul><li>a</li><li>b<ul><li>c</li></ul></li></ul><p>x</p>");
    assert.equal(html("- a\n\n- b"), "<ul><li><p>a</p></li><li><p>b</p></li></ul>");
    assert.equal(html("3. three\n4. four"), "<ol start=\"3\"><li>three</li><li>four</li></ol>");
    assert.equal(html("- [x] done\n- [ ] open"),
        "<ul class=\"ui-markdown__tasks\">" +
        "<li class=\"ui-markdown__task\"><span class=\"ui-checkbox ui-input--small ui-readonly ui-markdown__check\"><input class=\"ui-checkbox__input\" type=\"checkbox\" name=\"ui-markdown-task\" tabindex=\"-1\" aria-readonly=\"true\" checked><span class=\"ui-checkbox__box\"></span></span>done</li>" +
        "<li class=\"ui-markdown__task\"><span class=\"ui-checkbox ui-input--small ui-readonly ui-markdown__check\"><input class=\"ui-checkbox__input\" type=\"checkbox\" name=\"ui-markdown-task\" tabindex=\"-1\" aria-readonly=\"true\"><span class=\"ui-checkbox__box\"></span></span>open</li></ul>");
    assert.equal(html("text\n2. not a list\n- but this is"), "<p>text\n2. not a list</p><ul><li>but this is</li></ul>");
    assert.equal(html("- a\n- b\n+ c"), "<ul><li>a</li><li>b</li></ul><ul><li>c</li></ul>");
});

test("code blocks, fenced and indented, highlighted when a language is known", () => {
    assert.equal(html("```\n<a> & *b*\n```"), "<pre class=\"ui-markdown__code\"><code>&lt;a&gt; &amp; *b*</code></pre>");
    assert.equal(html("    indented\n\n    more\n\ntext"), "<pre class=\"ui-markdown__code\"><code>indented\n\nmore</code></pre><p>text</p>");
    assert.equal(html("- item\n\n  ```js\n  x\n  ```"), "<ul><li><p>item</p><pre class=\"ui-markdown__code\" data-language=\"js\"><code>x</code></pre></li></ul>");
    assert.equal(renderMarkdown("~~~cs extra\nvar\n~~~", (text, info) => `[${info}:${text}]`, names, urls), "<pre class=\"ui-markdown__code\" data-language=\"cs\" data-ui-source-line=\"1\"><code>[cs:var]</code></pre>");
});

test("tables with alignments, escaped pipes and short rows", () => {
    assert.equal(html("| a | b | c |\n|:--|:-:|--:|\n| 1 | `x\\|y` |\n\nafter"),
        "<div class=\"ui-markdown__table\"><table><thead><tr><th class=\"ui-markdown__cell--left\">a</th><th class=\"ui-markdown__cell--center\">b</th>" +
        "<th class=\"ui-markdown__cell--right\">c</th></tr></thead><tbody><tr><td class=\"ui-markdown__cell--left\">1</td>" +
        "<td class=\"ui-markdown__cell--center\"><code>x|y</code></td><td class=\"ui-markdown__cell--right\"></td></tr></tbody></table></div><p>after</p>");
});

test("a table whose head has no words starts with its rows, and one word keeps the head", () => {
    assert.equal(html("|  |   |\n|---|--:|\n| Key | 1 |"),
        "<div class=\"ui-markdown__table\"><table><tbody><tr><td>Key</td><td class=\"ui-markdown__cell--right\">1</td></tr></tbody></table></div>");
    assert.equal(html("| | b |\n|---|---|\n| 1 | 2 |"),
        "<div class=\"ui-markdown__table\"><table><thead><tr><th></th><th>b</th></tr></thead><tbody><tr><td>1</td><td>2</td></tr></tbody></table></div>");
});

test("every block and item says the source line it starts on", () => {
    const lines = [...renderMarkdown("# A\n\ntext\nmore\n\n> quote\n>\n> inner\n\n- one\n\n  two\n- three\n\n| a |\n|---|\n\n```\nx\n```\n---", () => null, names, urls)
        .matchAll(/<(\w+)[^>]* data-ui-source-line="(\d+)"/g)].map(match => `${match[1]}:${match[2]}`);

    assert.deepEqual(lines, ["h1:1", "p:3", "blockquote:6", "p:6", "p:8", "li:10", "p:10", "p:12", "li:13", "p:13", "div:15", "pre:18", "hr:21"]);
});

test("an address with a backslash for a slash is another host and opens beside the page", () => {
    const external = "target=\"_blank\" rel=\"noopener noreferrer\"";

    // Two escaped backslashes in the source, two in the address.
    assert.ok(html("[a](\\\\\\\\evil.dev/x)").includes(external));
    assert.ok(html("[a](/\\evil.dev)").includes(external));
    assert.ok(!html("[a](/local/page)").includes(external));
});

test("a single-column table and a fence line holding a backtick", () => {
    assert.ok(html("| a |\n|---|\n| b |").startsWith("<div class=\"ui-markdown__table\">"));
    // A backtick fence's info string cannot hold a backtick, so the line is inline code and does not cut the paragraph short.
    assert.equal(html("text\n``` a`b\nmore"), "<p>text\n``` a`b\nmore</p>");
});

test("an http address written without its slashes is another host and opens beside the page", () => {
    const external = "target=\"_blank\" rel=\"noopener noreferrer\"";

    assert.ok(html("[a](http:evil.dev)").includes(external));
    assert.ok(html("[a](HTTPS:evil.dev)").includes(external));
    assert.ok(!html("[a](local:page)").includes(external));
});

test("quotes and lists nested past the deepest a document can mean read as text rather than running the stack out", () => {
    const quotes = html(">".repeat(20000) + " deep");
    const items = html("- ".repeat(20000) + "deep");

    assert.equal((quotes.match(/<blockquote>/g) ?? []).length, 64);
    assert.equal((items.match(/<ul>/g) ?? []).length, 64);
});

// The framework's link rule refuses a control character or a space anywhere, so none can hide another host behind it.
test("an address with a control character or a space in it is no link", () => {
    assert.equal(html("[a](<\u0001//evil.dev/x>) [b](<\u001f https://evil.dev>) [c](</\t/evil.dev>) [d](<\u0001/local/page>)"), "<p>a b c d</p>");
});

test("a closing run of hashes goes after the opening's own space too, and a title in parentheses holds none unescaped", () => {
    assert.equal(html("### ###"), "<h3></h3>");
    assert.equal(html("# #"), "<h1></h1>");
    assert.equal(html("# a#"), "<h1>a#</h1>");
    assert.equal(html("# a \\#"), "<h1>a #</h1>");
    assert.equal(html("[a](x (b \\( c))"), "<p><a href=\"x\" title=\"b ( c\">a</a></p>");
    assert.equal(html("[a](x (b (c)))"), "<p>[a](x (b (c)))</p>");
});
