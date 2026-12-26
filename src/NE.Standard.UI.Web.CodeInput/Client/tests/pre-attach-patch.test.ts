// Server value patches delivered in the same batch as a freshly inserted CodeInput attach the editor on demand instead of dropping them.

import assert from "node:assert/strict";
import test from "node:test";
import type { PluginEngineContext } from "ne-standard-ui";
import { ContentClass, CountAttribute, DetectedLineEndingAttribute, FindAttribute, HighlightClass, ReplaceAttribute, ReplaceRowClass, ScrollerClass, SearchAttribute, SearchPanelClass, SearchToggleAttribute, ShowSearchButtonAlwaysAttribute, ShowSearchButtonAttribute, TextClass } from "../src/code-editor-dom.ts";

class MockStyle {
    private readonly values = new Map<string, string>();

    public getPropertyValue(name: string): string {
        return this.values.get(name) ?? "";
    }

    public setProperty(name: string, value: string): void {
        this.values.set(name, value);
    }
}

class MockElement {
    public readonly attributes = new Map<string, string>();
    public readonly children: MockElement[] = [];
    public parentElement: MockElement | null = null;
    public readonly classList: { contains: (name: string) => boolean };
    public readonly style = new MockStyle();
    public tagName = "DIV";
    public className = "";
    public innerHTML = "";
    public textContent = "";
    public isConnected = true;
    public hidden = false;
    public readOnly = false;
    public value = "";
    public selectionStart = 0;
    public selectionEnd = 0;
    public selectionDirection: "forward" | "backward" | "none" = "none";

    public constructor() {
        this.classList = {
            contains: name => this.className.split(/\s+/).includes(name)
        };
    }

    public get childElementCount(): number {
        return this.children.length;
    }

    public get previousElementSibling(): MockElement | null {
        if (this.parentElement === null)
            return null;

        const index = this.parentElement.children.indexOf(this);

        return index > 0 ? this.parentElement.children[index - 1] : null;
    }

    public matches(selector: string): boolean {
        return selector.split(",").some(part => {
            const trimmed = part.trim();

            if (trimmed.startsWith("."))
                return this.classList.contains(trimmed.slice(1));

            if (trimmed.startsWith("[") && trimmed.endsWith("]"))
                return this.hasAttribute(trimmed.slice(1, -1));

            return this.tagName.toLowerCase() === trimmed.toLowerCase();
        });
    }

    public querySelector(selector: string): MockElement | null {
        for (const child of this.children) {
            if (selector === `textarea.${TextClass}` && child.matches(`.${TextClass}`))
                return child;

            if (selector.endsWith(" input") && child.matches(selector.slice(0, -6)))
                return child.querySelector("input");

            if (child.matches(selector))
                return child;

            const nested = child.querySelector(selector);

            if (nested !== null)
                return nested;
        }

        return null;
    }

    public querySelectorAll(): MockElement[] {
        return [];
    }

    public replaceChildren(...nodes: MockElement[]): void {
        for (const child of this.children)
            child.parentElement = null;

        this.children.length = 0;
        for (const node of nodes) {
            node.parentElement = this;
            this.children.push(node);
        }
        if (nodes.length === 0)
            this.innerHTML = "";
    }

    public appendChild(node: MockElement): MockElement {
        node.parentElement = this;
        this.children.push(node);
        return node;
    }

    public insertBefore(node: MockElement, before: MockElement | null): MockElement {
        node.parentElement = this;
        const index = before === null ? -1 : this.children.indexOf(before);

        if (index >= 0)
            this.children.splice(index, 0, node);
        else
            this.children.push(node);

        return node;
    }

    public getAttribute(name: string): string | null {
        return this.attributes.get(name) ?? null;
    }

    public setAttribute(name: string, value: string): void {
        this.attributes.set(name, value);
    }

    public hasAttribute(name: string): boolean {
        return this.attributes.has(name);
    }

    public removeAttribute(name: string): void {
        this.attributes.delete(name);
    }

    public toggleAttribute(name: string, force?: boolean): boolean {
        const next = force ?? !this.hasAttribute(name);

        if (next)
            this.setAttribute(name, "");
        else
            this.removeAttribute(name);

        return next;
    }

    public closest(selector: string): MockElement | null {
        return this.matches(selector) ? this : (this.parentElement?.closest(selector) ?? null);
    }

    public contains(target: MockElement | null): boolean {
        if (target === null)
            return false;

        if (target === this)
            return true;

        return this.children.some(child => child.contains(target));
    }

    public addEventListener(): void {
    }

    public removeEventListener(): void {
    }
}

class MockTextArea extends MockElement {}

Object.assign(globalThis, {
    HTMLElement: MockElement,
    HTMLTextAreaElement: MockTextArea,
    getComputedStyle: () => new MockStyle(),
    requestAnimationFrame: () => 0,
    document: {
        activeElement: null,
        baseURI: "https://example.com/",
        addEventListener: () => undefined,
        removeEventListener: () => undefined,
        createElement: () => new MockElement()
    }
});

const { CodeInputEngine } = await import("../src/code-input-engine.ts");

test("a server Value patch arriving before MutationObserver runs attaches CodeInput and preserves CRLF detection without duplicate attach", () => {
    type PatchChange = { readonly components: readonly Element[]; readonly propertyName: string; readonly value: unknown; readonly local: boolean };
    const hooks: {
        patchHandler: ((change: PatchChange) => void) | null;
        attachCallback: ((roots: Iterable<HTMLElement>) => void) | null;
    } = {
        patchHandler: null,
        attachCallback: null
    };
    let sizeWatches = 0;

    const context = {
        root: { querySelectorAll: () => [] },
        names: {
            readOnlyClass: "ui-readonly",
            ownsKeys: "data-ui-owns-keys",
            selectClass: "ui-select"
        },
        urls: { isImageSource: () => true },
        states: { isInert: () => false, observeReadOnly: () => () => undefined, observeInert: () => () => undefined },
        shortcuts: { matches: () => false, isComposing: () => false },
        strings: { text: (k: string) => k, format: (k: string) => k, onChange: () => () => {} },
        values: { readBound: () => "" },
        properties: {
            set: () => true,
            onChange: (handler: (change: PatchChange) => void) => {
                hooks.patchHandler = handler;
                return () => undefined;
            }
        },
        selection: {},
        validation: {},
        uploads: {},
        observeSize: () => {
            sizeWatches++;
            return () => undefined;
        },
        observeComponents: (_root: unknown, _selector: string, _options: unknown, cb: (roots: Iterable<HTMLElement>) => void) => {
            if (hooks.attachCallback === null)
                hooks.attachCallback = cb;

            return { disconnect: () => undefined };
        }
    } as unknown as PluginEngineContext;

    const engine = new CodeInputEngine(context);

    const textarea = new MockTextArea();
    textarea.className = TextClass;
    textarea.value = "first\r\nsecond";

    const highlight = new MockElement();
    highlight.className = HighlightClass;

    const content = new MockElement();
    content.className = ContentClass;
    content.children.push(highlight, textarea);

    const scroller = new MockElement();
    scroller.className = ScrollerClass;
    scroller.children.push(content);

    const root = new MockElement();
    root.className = "ui-code-input";
    root.children.push(scroller);

    // Server patch arrives synchronously before MutationObserver delivers `root`.
    hooks.patchHandler?.({
        components: [root as unknown as Element],
        propertyName: "Value",
        value: "first\r\nsecond",
        local: false
    });

    assert.equal(sizeWatches, 1);
    assert.equal(root.getAttribute(DetectedLineEndingAttribute), "crlf");
    assert.equal(scroller.getAttribute("data-ui-owns-keys"), "");
    assert.match(highlight.innerHTML, /first/);

    // Subsequent MutationObserver callback must revive/update settings without attaching a second editor.
    hooks.attachCallback?.([root as unknown as HTMLElement]);
    assert.equal(sizeWatches, 1);

    engine.dispose();
});

test("CodeInputEngine attachObserver enables addedOnly, ownAttributes and ignoreInside", () => {
    let attachOptions: { readonly addedOnly?: boolean; readonly ownAttributes?: boolean; readonly ignoreInside?: boolean | string } | null = null;

    const context = {
        root: { querySelectorAll: () => [] },
        names: { readOnlyClass: "ui-readonly", ownsKeys: "data-ui-owns-keys", selectClass: "ui-select" },
        urls: { isImageSource: () => true },
        states: { isInert: () => false, observeReadOnly: () => () => undefined, observeInert: () => () => undefined },
        shortcuts: { matches: () => false, isComposing: () => false },
        strings: { text: (k: string) => k, format: (k: string) => k, onChange: () => () => {} },
        values: { readBound: () => "" },
        properties: { set: () => true, onChange: () => () => undefined },
        selection: {},
        validation: {},
        uploads: {},
        observeSize: () => () => undefined,
        observeComponents: (_root: unknown, _selector: string, options: { readonly addedOnly?: boolean; readonly ownAttributes?: boolean; readonly ignoreInside?: boolean | string }) => {
            if (attachOptions === null)
                attachOptions = options;

            return { disconnect: () => undefined };
        }
    } as unknown as PluginEngineContext;

    Object.assign(globalThis, { Element: MockElement });
    const engine = new CodeInputEngine(context);

    const opts = attachOptions as { readonly addedOnly?: boolean; readonly ownAttributes?: boolean; readonly ignoreInside?: boolean | string } | null;
    assert.ok(opts !== null);
    assert.equal(opts.addedOnly, true);
    assert.equal(opts.ownAttributes, true);
    assert.equal(opts.ignoreInside, true);

    engine.dispose();
});

test("CodeEditor attaches cleanly to a searchToggle already moved into the field-expand dialog header", () => {
    let attachCallback: ((roots: Iterable<HTMLElement>) => void) | null = null;

    const context = {
        root: { querySelectorAll: () => [] },
        names: { readOnlyClass: "ui-readonly", ownsKeys: "data-ui-owns-keys", selectClass: "ui-select", buttonClass: "ui-button", textInputClass: "ui-text-input" },
        urls: { isImageSource: () => true },
        states: { isInert: () => false, observeReadOnly: () => () => undefined, observeInert: () => () => undefined },
        shortcuts: { matches: () => false, isComposing: () => false },
        strings: { text: (k: string) => k, format: (k: string) => k, onChange: () => () => {} },
        values: { readBound: () => "" },
        properties: { set: () => true, onChange: () => () => undefined },
        selection: {},
        validation: { mark: () => undefined },
        uploads: {},
        observeSize: () => () => undefined,
        observeComponents: (_root: unknown, _selector: string, _options: unknown, cb: (roots: Iterable<HTMLElement>) => void) => {
            if (attachCallback === null)
                attachCallback = cb;

            return { disconnect: () => undefined };
        }
    } as unknown as PluginEngineContext;

    const engine = new CodeInputEngine(context);

    const textarea = new MockTextArea();
    textarea.className = TextClass;
    const highlight = new MockElement();
    highlight.className = HighlightClass;
    const content = new MockElement();
    content.className = ContentClass;
    content.appendChild(highlight);
    content.appendChild(textarea);
    const scroller = new MockElement();
    scroller.className = ScrollerClass;
    scroller.appendChild(content);

    const findInput = new MockElement();
    findInput.tagName = "INPUT";
    const findWrap = new MockElement();
    findWrap.setAttribute(FindAttribute, "");
    findWrap.appendChild(findInput);

    const replaceInput = new MockElement();
    replaceInput.tagName = "INPUT";
    const replaceWrap = new MockElement();
    replaceWrap.setAttribute(ReplaceAttribute, "");
    replaceWrap.appendChild(replaceInput);

    const replaceRow = new MockElement();
    replaceRow.className = ReplaceRowClass;
    replaceRow.appendChild(replaceWrap);

    const count = new MockElement();
    count.setAttribute(CountAttribute, "");

    const searchPanel = new MockElement();
    searchPanel.className = SearchPanelClass;
    searchPanel.appendChild(findWrap);
    searchPanel.appendChild(replaceRow);
    searchPanel.appendChild(count);

    const root = new MockElement();
    root.className = "ui-code-input";
    root.setAttribute(SearchAttribute, "");
    root.setAttribute(ShowSearchButtonAttribute, "");
    root.setAttribute(ShowSearchButtonAlwaysAttribute, "");
    root.appendChild(searchPanel);
    root.appendChild(scroller);

    const searchToggle = new MockElement();
    searchToggle.hidden = true;
    searchToggle.setAttribute(SearchToggleAttribute, "");

    const dialogHeader = new MockElement();
    dialogHeader.appendChild(searchToggle);
    const dialogBody = new MockElement();
    dialogBody.appendChild(root);
    const dialogSurface = new MockElement();
    dialogSurface.appendChild(dialogHeader);
    dialogSurface.appendChild(dialogBody);
    const dialog = new MockElement();
    dialog.tagName = "DIALOG";
    dialog.appendChild(dialogSurface);

    const attach = attachCallback as ((roots: Iterable<HTMLElement>) => void) | null;
    attach?.([root as unknown as HTMLElement]);
    assert.equal(searchToggle.hidden, false);
    assert.equal(searchToggle.hasAttribute(ShowSearchButtonAlwaysAttribute), true);

    engine.dispose();
});
