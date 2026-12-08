// Server value patches delivered in the same batch as a freshly inserted CodeInput attach the editor on demand instead of dropping them.

import assert from "node:assert/strict";
import test from "node:test";
import type { PluginEngineContext } from "ne-standard-ui";
import { ContentClass, DetectedLineEndingAttribute, HighlightClass, ScrollerClass, TextClass } from "../src/code-editor-dom.ts";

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
    public readonly classList: { contains: (name: string) => boolean };
    public readonly style = new MockStyle();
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

    public matches(selector: string): boolean {
        return selector.split(",").some(part => {
            const trimmed = part.trim();

            return trimmed.startsWith(".") && this.classList.contains(trimmed.slice(1));
        });
    }

    public querySelector(selector: string): MockElement | null {
        for (const child of this.children) {
            if (selector === `textarea.${TextClass}` && child.matches(`.${TextClass}`))
                return child;

            if (selector.startsWith(".") && child.matches(selector))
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
        this.children.length = 0;
        this.children.push(...nodes);
        if (nodes.length === 0)
            this.innerHTML = "";
    }

    public appendChild(node: MockElement): MockElement {
        this.children.push(node);
        return node;
    }

    public insertBefore(node: MockElement, before: MockElement | null): MockElement {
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
        states: { isInert: () => false },
        shortcuts: { matches: () => false, isComposing: () => false },
        strings: { text: (k: string) => k, format: (k: string) => k, onChange: () => () => {} },
        values: { readBound: () => "" },
        properties: { set: () => true },
        selection: {},
        validation: {},
        uploads: {},
        observeSize: () => {
            sizeWatches++;
            return () => undefined;
        },
        propertyPatchEngine: {
            addValueChangeHandler: (handler: (change: PatchChange) => void) => {
                hooks.patchHandler = handler;
                return () => undefined;
            }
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
