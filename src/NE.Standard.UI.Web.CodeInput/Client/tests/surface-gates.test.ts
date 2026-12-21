// Surface inert and MaxLength gates, and engine disposal over a minimal stand-in DOM.

import assert from "node:assert/strict";
import test from "node:test";
import type { PluginEngineContext } from "ne-standard-ui";
import { CodeEditorSurface } from "../src/code-editor-surface.ts";
import { ContentClass, CountAttribute, FindAttribute, HighlightClass, MarkdownSourceAttribute, ReplaceAttribute, ReplaceRowClass, RootClass, ScrollerClass, SearchAttribute, SearchPanelClass, TextClass } from "../src/code-editor-dom.ts";
import { CodeInputEngine } from "../src/code-input-engine.ts";
import { MarkdownDisplayEngine } from "../src/markdown-display-engine.ts";
import { singleSelection } from "../src/selections.ts";

const docListeners = new Map<string, Set<EventListener>>();

Object.assign(globalThis, {
    Event: class {
        public readonly type: string;
        public constructor(type: string) {
            this.type = type;
        }
    },
    InputEvent: class {
        public readonly type: string;
        public readonly inputType: string;
        public constructor(type: string, init?: { inputType?: string }) {
            this.type = type;
            this.inputType = init?.inputType ?? "";
        }
    },
    document: {
        activeElement: null,
        baseURI: "https://example.com/",
        addEventListener: (type: string, listener: EventListener) => {
            const set = docListeners.get(type) ?? new Set<EventListener>();

            set.add(listener);
            docListeners.set(type, set);
        },
        removeEventListener: (type: string, listener: EventListener) => {
            docListeners.get(type)?.delete(listener);
        },
        createElement: () => ({
            className: "",
            innerHTML: "",
            content: { firstElementChild: null },
            setAttribute: () => undefined
        })
    }
});

type StubSurface = {
    readonly surface: CodeEditorSurface;
    readonly events: string[];
    value: string;
    maxLength: string | null;
    inert: boolean;
    readOnly: boolean;
};

function makeSurface(initial: string, maxLength: string | null = null): StubSurface {
    const events: string[] = [];
    const state = {
        value: initial,
        maxLength,
        inert: false,
        readOnly: false
    };
    let selection = singleSelection(initial.length);

    const textarea = {
        get value(): string {
            return state.value;
        },
        set value(next: string) {
            state.value = next;
        },
        get readOnly(): boolean {
            return state.readOnly;
        },
        selectionStart: initial.length,
        selectionEnd: initial.length,
        getAttribute: (name: string) => (name === "maxlength" ? state.maxLength : null),
        setRangeText: (replacement: string, start: number, end: number) => {
            state.value = state.value.slice(0, start) + replacement + state.value.slice(end);
        },
        dispatchEvent: (event: Event) => {
            events.push(event.type);
            return true;
        }
    } as unknown as HTMLTextAreaElement;

    const root = {
        style: {
            getPropertyValue: () => "",
            setProperty: () => undefined
        }
    } as unknown as HTMLElement;

    const highlight = {
        childElementCount: 0,
        innerHTML: "",
        children: [],
        replaceChildren: () => undefined
    } as unknown as HTMLElement;

    const surface = new CodeEditorSurface(
        { root, textarea, highlight, position: null },
        { text: key => key, format: key => key, write: () => undefined, resolveText: () => "", resolve: () => "", onChange: () => () => undefined },
        () => "plain-text",
        {
            read: () => selection,
            write: next => {
                selection = next;
            },
            virtualColumns: () => 0
        },
        () => undefined,
        () => state.inert
    );

    return Object.assign(state, { surface, events });
}

test("an inert field refuses programmatic edits, undo, and Ctrl+S save", () => {
    const stage = makeSurface("abc");

    stage.surface.apply([{ from: 3, to: 3, text: "d" }], singleSelection(4), "typing");
    assert.equal(stage.value, "abcd");

    stage.events.length = 0;
    stage.inert = true;

    assert.equal(stage.surface.isLocked, true);
    assert.equal(stage.surface.apply([{ from: 4, to: 4, text: "e" }], singleSelection(5), "typing"), null);
    stage.surface.undo();
    stage.surface.save();

    assert.equal(stage.value, "abcd");
    assert.deepEqual(stage.events, []);

    stage.inert = false;
    stage.surface.save();
    assert.deepEqual(stage.events, ["change", "code-save"]);
});

test("MaxLength blocks programmatic edits that exceed the cap while permitting shortening of an over-limit text", () => {
    const stage = makeSurface("abcd", "5");

    // Within limit (4 -> 5): accepted.
    assert.notEqual(stage.surface.replaceRange(4, 4, "e"), false);
    assert.equal(stage.value, "abcde");

    // Past limit (5 -> 7): refused without mutating text or raising input.
    stage.events.length = 0;
    assert.equal(stage.surface.replaceRange(5, 5, "fg"), false);
    assert.equal(stage.value, "abcde");
    assert.deepEqual(stage.events, []);

    // Controller pushed an over-limit text (8 > 5): shortening (8 -> 6) is accepted, growing (6 -> 7) is refused.
    stage.value = "abcdefgh";
    stage.surface.textPushed();
    assert.equal(stage.surface.replaceRange(6, 8, ""), true);
    assert.equal(stage.value, "abcdef");
    assert.equal(stage.surface.replaceRange(6, 6, "g"), false);
    assert.equal(stage.value, "abcdef");

    // `applyFor` completes anchored picture edits even while inert, and refuses edits that exceed MaxLength.
    const fresh = makeSurface("", "8");
    const anchor = fresh.surface.apply([{ from: 0, to: 0, text: "[p]" }], singleSelection(3), "typing");

    assert.notEqual(anchor, null);
    fresh.inert = true;
    assert.equal(fresh.surface.applyFor(anchor!, { from: 0, to: 3, text: "![a](/12345)" }), false);
    assert.equal(fresh.value, "[p]");
    assert.equal(fresh.surface.applyFor(anchor!, { from: 0, to: 3, text: "![a](/1)" }), true);
    assert.equal(fresh.value, "![a](/1)");
});

test("CodeInputEngine and MarkdownDisplayEngine dispose observers, subscriptions, and selectionchange listener", () => {
    let disconnected = 0;
    let stringsStopped = 0;
    let patchesStopped = 0;

    docListeners.clear();

    const context = {
        root: {
            querySelectorAll: () => []
        },
        names: {},
        urls: {},
        strings: {
            onChange: () => () => {
                stringsStopped++;
            }
        },
        propertyPatchEngine: {
            addValueChangeHandler: () => () => {
                patchesStopped++;
            }
        },
        observeComponents: () => ({
            disconnect: () => {
                disconnected++;
            }
        })
    } as unknown as PluginEngineContext;

    const editors = new CodeInputEngine(context);
    const markdown = new MarkdownDisplayEngine(context);

    assert.equal(docListeners.get("selectionchange")?.size, 1);

    editors.dispose();
    markdown.dispose();

    assert.equal(disconnected, 4);
    assert.equal(stringsStopped, 1);
    assert.equal(patchesStopped, 1);
    assert.equal(docListeners.get("selectionchange")?.size, 0);
});

test("off-screen CodeEditorSurface defers highlight DOM until laid out or queried, while keeping caret position accurate", () => {
    let laidOut = false;
    let hiddenAncestor: object | null = {};
    let writtenPosition: Readonly<Record<string, unknown>> | null | undefined;
    const rawHighlight = {
        childElementCount: 0,
        innerHTML: "",
        children: [] as unknown[],
        replaceChildren: () => {
            rawHighlight.innerHTML = "";
            rawHighlight.childElementCount = 0;
            rawHighlight.children = [];
        }
    };
    const highlight = rawHighlight as unknown as HTMLElement;

    const textarea = {
        value: "first\nsecond",
        readOnly: false,
        selectionStart: 8,
        selectionEnd: 8,
        getAttribute: () => null,
        setRangeText: () => undefined,
        dispatchEvent: () => true
    } as unknown as HTMLTextAreaElement;

    const root = {
        isConnected: true,
        closest: () => hiddenAncestor,
        checkVisibility: () => laidOut,
        style: {
            getPropertyValue: () => "",
            setProperty: () => undefined
        }
    } as unknown as HTMLElement;

    const surface = new CodeEditorSurface(
        { root, textarea, highlight, position: {} as HTMLElement },
        {
            text: key => key,
            format: key => key,
            write: (_el, _attr, _key, args) => {
                writtenPosition = args;
            },
            resolveText: () => "",
            resolve: () => "",
            onChange: () => () => undefined
        },
        () => "plain-text",
        { read: () => singleSelection(8), write: () => undefined, virtualColumns: () => 0 },
        () => undefined
    );

    surface.renderAll();
    surface.writePosition();

    // Deferred while inside a hidden tab or folded details: zero highlighted DOM built, yet line 2 column 3 is reported.
    assert.equal(highlight.innerHTML, "");
    assert.deepEqual(writtenPosition, { line: 2, column: 3 });

    // Flushing while still hidden stays deferred.
    surface.flushDeferredRender();
    assert.equal(highlight.innerHTML, "");

    // Revealed on screen: flush builds the highlighted lines immediately.
    hiddenAncestor = null;
    laidOut = true;
    surface.flushDeferredRender();
    assert.notEqual(highlight.innerHTML, "");

    // Hidden again on a server push, then queried synchronously via `lines`: renders on demand.
    laidOut = false;
    textarea.value = "one\ntwo\nthree";
    surface.renderAll();
    assert.equal(surface.lines.count, 3);
});

test("off-screen MarkdownDisplayEngine defers parsing and code highlighting until revealed and releases size watches on reveal or dispose", () => {
    let laidOut = false;
    let hiddenAncestor: object | null = {};
    let sizeCallback: (() => void) | null = null;
    let sizeStopped = 0;
    let markdown = "# Title\n\n```ts\nconst x = 1;\n```";

    const body = {
        innerHTML: "",
        children: [] as unknown[]
    } as unknown as HTMLElement;

    const root = {
        isConnected: true,
        getAttribute: (name: string) => (name === MarkdownSourceAttribute ? markdown : null),
        hasAttribute: () => false,
        closest: (selector: string) => (selector === "a" ? null : hiddenAncestor),
        checkVisibility: () => laidOut,
        querySelector: () => body
    } as unknown as HTMLElement;

    let onMutation: ((roots: Iterable<HTMLElement>) => void) | null = null;

    const context = {
        root: {
            querySelectorAll: () => [root]
        },
        names: {
            sourceLine: "data-ui-source-line",
            readOnlyClass: "ui-readonly",
            checkboxClass: "ui-checkbox",
            checkboxInputClass: "ui-checkbox__input",
            checkboxBoxClass: "ui-checkbox__box",
            smallInputClass: "ui-size--sm"
        },
        urls: {
            isSafeLink: () => true,
            isExternalLink: () => false,
            isImageSource: () => true,
            asBrowserReads: (url: string) => url
        },
        observeSize: (_el: Element, callback: () => void) => {
            sizeCallback = callback;
            return () => {
                sizeStopped++;
            };
        },
        observeComponents: (_root: ParentNode, _selector: string, _options: unknown, callback: (roots: Iterable<HTMLElement>) => void) => {
            onMutation = callback;
            return { disconnect: () => undefined };
        }
    } as unknown as PluginEngineContext;

    const engine = new MarkdownDisplayEngine(context);

    // Initially inside a hidden tab/section: zero Markdown HTML rendered and one size watch armed.
    assert.equal(body.innerHTML, "");
    assert.notEqual(sizeCallback, null);
    assert.equal(sizeStopped, 0);

    // Source updates while still hidden stay deferred without arming duplicate watches.
    markdown = "# Updated\n\nParagraph";
    onMutation!([root]);
    assert.equal(body.innerHTML, "");
    assert.equal(sizeStopped, 0);

    // Revealed on screen: size callback flushes the latest source and releases the size watch.
    hiddenAncestor = null;
    laidOut = true;
    sizeCallback!();
    assert.match(body.innerHTML, /<h1[^>]*>Updated<\/h1>/);
    assert.equal(sizeStopped, 1);

    // Hidden again on a subsequent update, then engine disposed: remaining size watch is released.
    laidOut = false;
    markdown = "# Hidden Again";
    onMutation!([root]);
    assert.equal(sizeStopped, 1);
    engine.dispose();
    assert.equal(sizeStopped, 2);
});

test("CodeInputEngine inertObserver tracks ancestor disabled, loading and inert states, closes find/replace, and blocks rootKey chords while locked", () => {
    class StubElement {
        public hidden = false;
        public value = "";
        public readOnly = false;
        public selectionStart = 0;
        public selectionEnd = 0;
        public childElementCount = 0;
        public innerHTML = "";
        public children: StubElement[] = [];
        public parent: StubElement | null = null;
        public readonly attrs = new Map<string, string>();
        public readonly classes = new Set<string>();
        public readonly listeners = new Map<string, EventListener[]>();
        public readonly style = { getPropertyValue: () => "", setProperty: () => undefined };

        public constructor(classes: readonly string[] = [], attrs: Readonly<Record<string, string>> = {}) {
            for (const c of classes)
                this.classes.add(c);
            for (const [k, v] of Object.entries(attrs))
                this.attrs.set(k, v);
        }

        public readonly classList = {
            contains: (name: string) => this.classes.has(name),
            add: (name: string) => void this.classes.add(name),
            remove: (name: string) => void this.classes.delete(name),
            toggle: (name: string, force?: boolean) => {
                const on = force ?? !this.classes.has(name);
                if (on) this.classes.add(name);
                else this.classes.delete(name);
                return on;
            }
        };

        public get isConnected(): boolean {
            return true;
        }

        public append(...items: StubElement[]): this {
            for (const item of items) {
                item.parent = this;
                this.children.push(item);
            }
            return this;
        }

        public contains(other: unknown): boolean {
            for (let cur = other instanceof StubElement ? other : null; cur !== null; cur = cur.parent) {
                if (cur === this)
                    return true;
            }
            return false;
        }

        public hasAttribute(name: string): boolean {
            return this.attrs.has(name);
        }

        public getAttribute(name: string): string | null {
            return this.attrs.get(name) ?? null;
        }

        public setAttribute(name: string, val: string): void {
            this.attrs.set(name, val);
        }

        public toggleAttribute(name: string, force?: boolean): boolean {
            const on = force ?? !this.attrs.has(name);
            if (on) this.attrs.set(name, "");
            else this.attrs.delete(name);
            return on;
        }

        public matches(selector: string): boolean {
            return selector === ".ui-code-input" && this.classes.has("ui-code-input");
        }

        public closest(selector: string): StubElement | null {
            if (selector === ".ui-disabled, .ui-loading, [inert]" && (this.classes.has("ui-disabled") || this.classes.has("ui-loading") || this.attrs.has("inert")))
                return this;

            return this.parent?.closest(selector) ?? null;
        }

        public checkVisibility(): boolean {
            return true;
        }

        public appendChild(node: StubElement): StubElement {
            node.parent = this;
            this.children.push(node);
            return node;
        }

        public insertBefore(node: StubElement, before: StubElement | null): StubElement {
            node.parent = this;
            const index = before === null ? -1 : this.children.indexOf(before);
            if (index >= 0) this.children.splice(index, 0, node);
            else this.children.push(node);
            return node;
        }

        public removeAttribute(name: string): void {
            this.attrs.delete(name);
        }

        public removeEventListener(): void {}

        public replaceChildren(...nodes: StubElement[]): void {
            this.children = [...nodes];
            for (const n of nodes)
                n.parent = this;
        }

        public focus(): void {
            (document as unknown as { activeElement: unknown }).activeElement = this;
        }

        public select(): void {}

        public setRangeText(rep: string, start: number, end: number): void {
            this.value = this.value.slice(0, start) + rep + this.value.slice(end);
        }

        public addEventListener(type: string, fn: EventListener): void {
            const list = this.listeners.get(type) ?? [];
            list.push(fn);
            this.listeners.set(type, list);
        }

        public dispatchEvent(event: Event): boolean {
            for (const fn of this.listeners.get(event.type) ?? [])
                fn(event);
            return true;
        }

        public querySelector(selector: string): StubElement | null {
            return this.querySelectorAll(selector)[0] ?? null;
        }

        public querySelectorAll(selector: string): StubElement[] {
            const out: StubElement[] = [];
            const visit = (node: StubElement): void => {
                for (const child of node.children) {
                    if (
                        (selector === `.${RootClass}` && child.classes.has(RootClass))
                        || (selector === `textarea.${TextClass}` && child.classes.has(TextClass))
                        || (selector === `.${ScrollerClass}` && child.classes.has(ScrollerClass))
                        || (selector === `.${ContentClass}` && child.classes.has(ContentClass))
                        || (selector === `.${HighlightClass}` && child.classes.has(HighlightClass))
                        || (selector === `.${SearchPanelClass}` && child.classes.has(SearchPanelClass))
                        || (selector === `[${FindAttribute}] input` && child.attrs.has("data-find-input"))
                        || (selector === `[${ReplaceAttribute}] input` && child.attrs.has("data-replace-input"))
                        || (selector === `.${ReplaceRowClass}` && child.classes.has(ReplaceRowClass))
                        || (selector === `[${CountAttribute}]` && child.attrs.has(CountAttribute))
                    ) {
                        out.push(child);
                    }
                    visit(child);
                }
            };
            visit(this);
            return out;
        }
    }

    const prevElement = (globalThis as { Element?: unknown }).Element;
    const doc = document as unknown as { createElement: () => unknown };
    const prevCreate = doc.createElement;
    (globalThis as { Element?: unknown }).Element = StubElement;
    doc.createElement = () => new StubElement();

    try {
        const textarea = new StubElement([TextClass]);
        textarea.value = "alpha beta";
        const highlight = new StubElement([HighlightClass]);
        const content = new StubElement([ContentClass]).append(highlight, textarea);
        const scroller = new StubElement([ScrollerClass]).append(content);
        const findInput = new StubElement([], { "data-find-input": "" });
        const replaceInput = new StubElement([], { "data-replace-input": "" });
        const replaceRow = new StubElement([ReplaceRowClass]).append(replaceInput);
        const count = new StubElement([], { [CountAttribute]: "" });
        const searchPanel = new StubElement([SearchPanelClass]).append(findInput, replaceRow, count);
        searchPanel.hidden = true;

        const editorRoot = new StubElement([RootClass], { [SearchAttribute]: "" }).append(searchPanel, scroller);
        const ancestor = new StubElement(["ui-card"]).append(editorRoot);
        const sibling = new StubElement(["ui-card"]);
        const page = new StubElement().append(ancestor, sibling);

        type InertObserverInit = { readonly attributeFilter?: readonly string[]; readonly relevant?: (m: MutationRecord) => boolean };
        const captured: { init: InertObserverInit | null; callback: ((roots: Iterable<HTMLElement>) => void) | null } = { init: null, callback: null };

        const context = {
            root: page,
            names: { readOnlyClass: "ui-readonly", buttonClass: "ui-button", invalidAttribute: "data-ui-invalid" },
            urls: {},
            states: {
                isInert: (el: StubElement) => el.closest(".ui-disabled, .ui-loading, [inert]") !== null,
                isReadOnly: () => false,
                setDisabled: () => undefined
            },
            validation: { setInvalid: () => undefined },
            shortcuts: {
                isComposing: () => false,
                isPlainKey: () => true,
                matches: (e: { ctrlKey?: boolean; key?: string }, chord: string) =>
                    (chord === "Ctrl+F" && e.ctrlKey === true && e.key === "f")
                    || (chord === "Ctrl+S" && e.ctrlKey === true && e.key === "s")
            },
            strings: { text: (k: string) => k, format: (k: string) => k, write: () => undefined, resolveText: () => "", resolve: () => "", onChange: () => () => undefined },
            propertyPatchEngine: { addValueChangeHandler: () => () => undefined },
            observeSize: () => () => undefined,
            observeComponents: (_r: unknown, _sel: string, init: InertObserverInit, cb: (roots: Iterable<HTMLElement>) => void) => {
                if (init.attributeFilter?.includes("inert") === true) {
                    captured.init = init;
                    captured.callback = cb;
                }
                return { disconnect: () => undefined };
            }
        } as unknown as PluginEngineContext;

        const engine = new CodeInputEngine(context);
        assert.ok(captured.init !== null && captured.callback !== null);

        // Open Find via Ctrl+F while active.
        editorRoot.dispatchEvent(Object.assign(new Event("keydown"), { ctrlKey: true, key: "f", defaultPrevented: false, preventDefault() { this.defaultPrevented = true; } }));
        assert.equal(searchPanel.hidden, false);

        // Unrelated sibling mutation is filtered out by `relevant`; ancestor `.ui-loading` mutation matches and closes Find.
        assert.equal(captured.init.relevant!({ target: sibling } as unknown as MutationRecord), false);
        assert.equal(captured.init.relevant!({ target: highlight } as unknown as MutationRecord), false);
        assert.equal(captured.init.relevant!({ target: ancestor } as unknown as MutationRecord), true);

        ancestor.classList.add("ui-loading");
        captured.callback([editorRoot as unknown as HTMLElement]);
        assert.equal(searchPanel.hidden, true);

        // While locked by ancestor `.ui-loading`, Ctrl+F and Ctrl+S on `rootKey` are refused.
        let saves = 0;
        textarea.addEventListener("save", () => {
            saves++;
        });
        editorRoot.dispatchEvent(Object.assign(new Event("keydown"), { ctrlKey: true, key: "f", defaultPrevented: false, preventDefault() { this.defaultPrevented = true; } }));
        editorRoot.dispatchEvent(Object.assign(new Event("keydown"), { ctrlKey: true, key: "s", defaultPrevented: false, preventDefault() { this.defaultPrevented = true; } }));
        assert.equal(searchPanel.hidden, true);
        assert.equal(saves, 0);

        // Once ancestor `.ui-loading` clears, a read-only editor (`textarea.readOnly = true`) still opens Find on `Ctrl+F`
        // and keeps Find open across non-inert ancestor class changes while refusing `Ctrl+S`.
        ancestor.classList.remove("ui-loading");
        textarea.readOnly = true;
        editorRoot.dispatchEvent(Object.assign(new Event("keydown"), { ctrlKey: true, key: "f", defaultPrevented: false, preventDefault() { this.defaultPrevented = true; } }));
        assert.equal(searchPanel.hidden, false);

        ancestor.classList.add("some-layout-marker");
        captured.callback([editorRoot as unknown as HTMLElement]);
        assert.equal(searchPanel.hidden, false);

        editorRoot.dispatchEvent(Object.assign(new Event("keydown"), { ctrlKey: true, key: "s", defaultPrevented: false, preventDefault() { this.defaultPrevented = true; } }));
        assert.equal(saves, 0);

        ancestor.setAttribute("inert", "");
        captured.callback([editorRoot as unknown as HTMLElement]);
        assert.equal(searchPanel.hidden, true);

        engine.dispose();
    }
    finally {
        doc.createElement = prevCreate;
        (globalThis as { Element?: unknown }).Element = prevElement;
    }
});

test("CodeEditorSurface and MarkdownDisplayEngine defer syntax-highlight DOM builds while an ancestor height transition is running", async () => {
    let finishTransition!: () => void;
    const finished = new Promise<void>(resolve => {
        finishTransition = resolve;
    });
    let playState: AnimationPlayState = "running";
    const expander = {
        contains: () => true
    };
    const fakeOwnerDoc = {
        getAnimations: () => [
            {
                playState,
                transitionProperty: "block-size",
                effect: { target: expander },
                finished
            }
        ]
    };

    // 1. CodeEditorSurface keeps `ui-code-input--deferred` and skips highlight DOM build while `<details>` is sliding open.
    const classes = new Set<string>();
    let hiddenAncestor: object | null = expander;
    let highlightHtml = "";
    const highlight = {
        get innerHTML() {
            return highlightHtml;
        },
        set innerHTML(value: string) {
            highlightHtml = value;
        },
        get childElementCount() {
            return highlightHtml.length > 0 ? 2 : 0;
        },
        replaceChildren() {
            highlightHtml = "";
        }
    } as unknown as HTMLElement;
    const textarea = {
        value: "const answer = 42;\nreturn answer;",
        readOnly: false,
        selectionStart: 0,
        selectionEnd: 0,
        getAttribute: () => null,
        setRangeText: () => undefined,
        dispatchEvent: () => true
    } as unknown as HTMLTextAreaElement;
    const editorRoot = {
        isConnected: true,
        ownerDocument: fakeOwnerDoc,
        closest: () => hiddenAncestor,
        checkVisibility: () => hiddenAncestor === null,
        classList: {
            add: (cls: string) => {
                classes.add(cls);
            },
            remove: (cls: string) => {
                classes.delete(cls);
            }
        },
        style: {
            getPropertyValue: () => "",
            setProperty: () => undefined
        }
    } as unknown as HTMLElement;

    const surface = new CodeEditorSurface(
        { root: editorRoot, textarea, highlight, position: null },
        { text: k => k, format: k => k, write: () => undefined, resolveText: () => "", resolve: () => "", onChange: () => () => undefined },
        () => "typescript",
        { read: () => singleSelection(0), write: () => undefined, virtualColumns: () => 0 },
        () => undefined
    );

    surface.renderAll();
    assert.equal(classes.has("ui-code-input--deferred"), true);
    assert.equal(highlight.innerHTML, "");

    // Expander opens and starts its 200ms block-size transition: ResizeObserver fires on frame 1, but highlight DOM waits.
    hiddenAncestor = null;
    surface.flushDeferredRender();
    assert.equal(highlight.innerHTML, "");
    assert.equal(classes.has("ui-code-input--deferred"), true);

    // 2. MarkdownDisplayEngine renders plain `<pre><code>` immediately for target height without token `<span>`s, then upgrades after transition.
    const mdBody = {
        innerHTML: "",
        children: [] as unknown[]
    } as unknown as HTMLElement;
    const mdRoot = {
        isConnected: true,
        ownerDocument: fakeOwnerDoc,
        getAttribute: (name: string) => (name === MarkdownSourceAttribute ? "```js\nconst n = 2;\n```" : null),
        hasAttribute: () => false,
        closest: () => null,
        checkVisibility: () => true,
        querySelector: () => mdBody
    } as unknown as HTMLElement;
    const mdEngine = new MarkdownDisplayEngine({
        root: { querySelectorAll: () => [mdRoot] },
        names: { sourceLine: "data-ui-source-line", readOnlyClass: "ui-readonly", checkboxClass: "ui-checkbox", checkboxInputClass: "ui-checkbox__input", checkboxBoxClass: "ui-checkbox__box", smallInputClass: "ui-input--small" },
        urls: { isSafe: () => true },
        observeComponents: () => ({ disconnect: () => undefined }),
        observeSize: () => () => undefined
    } as unknown as PluginEngineContext);

    assert.equal(mdBody.innerHTML.includes("<pre"), true);
    assert.equal(mdBody.innerHTML.includes("<span"), false, "no syntax token spans built mid-transition");

    // Ancestor block-size transition finishes: both CodeEditorSurface and MarkdownDisplayEngine build their syntax-highlighted DOM.
    playState = "finished";
    finishTransition();
    await new Promise(resolve => setTimeout(resolve, 0));

    assert.notEqual(highlight.innerHTML, "");
    assert.equal(classes.has("ui-code-input--deferred"), false);
    assert.equal(mdBody.innerHTML.includes("<span"), true, "fenced code block receives syntax token spans once transition settles");
    mdEngine.dispose();

    // 3. Chromium UA-shadow `<details>::details-content` fallback (`getAnimations()` empty, `blockSize < 2px` + `transitionDuration > 0`).
    let detailsBlockSize = "0px";
    const detailsEl = {
        tagName: "DETAILS",
        parentElement: null,
        hasAttribute: (name: string) => name === "open"
    };
    const uaDoc = {
        getAnimations: () => [],
        defaultView: {
            getComputedStyle: (_el: unknown, pseudo?: string) => (pseudo === "::details-content"
                ? { transitionProperty: "block-size, content-visibility", transitionDuration: "20ms, 0s", transitionDelay: "0s, 0s", blockSize: detailsBlockSize }
                : {})
        }
    };
    highlightHtml = "";
    classes.clear();
    let detailsClosed = true;
    const uaEditorRoot = {
        isConnected: true,
        ownerDocument: uaDoc,
        parentElement: detailsEl,
        closest: () => (detailsClosed ? detailsEl : null),
        checkVisibility: () => !detailsClosed,
        classList: {
            add: (cls: string) => { classes.add(cls); },
            remove: (cls: string) => { classes.delete(cls); }
        },
        style: { getPropertyValue: () => "", setProperty: () => undefined }
    } as unknown as HTMLElement;

    const uaSurface = new CodeEditorSurface(
        { root: uaEditorRoot, textarea, highlight, position: null },
        { text: k => k, format: k => k, write: () => undefined, resolveText: () => "", resolve: () => "", onChange: () => () => undefined },
        () => "typescript",
        { read: () => singleSelection(0), write: () => undefined, virtualColumns: () => 0 },
        () => undefined
    );

    uaSurface.renderAll();
    assert.equal(highlight.innerHTML, "");
    assert.equal(classes.has("ui-code-input--deferred"), true);

    detailsClosed = false;
    uaSurface.flushDeferredRender();
    assert.equal(highlight.innerHTML, "", "stays deferred while ::details-content blockSize is still near 0px");

    detailsBlockSize = "180px";
    await new Promise(resolve => setTimeout(resolve, 50));
    assert.notEqual(highlight.innerHTML, "");
    assert.equal(classes.has("ui-code-input--deferred"), false);

    // 4. Reduced motion short-circuits immediately without waiting for ::details-content timers.
    const { awaitAncestorHeightTransition } = await import("../src/height-transition.ts");
    const reducedEl = {
        ownerDocument: {
            defaultView: {
                matchMedia: (query: string) => ({ matches: query === "(prefers-reduced-motion: reduce)" })
            }
        }
    } as unknown as Element;

    assert.equal(awaitAncestorHeightTransition(reducedEl), null);
});
