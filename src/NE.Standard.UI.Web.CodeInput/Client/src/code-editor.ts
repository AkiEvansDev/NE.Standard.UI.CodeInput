// The coordinator for one code field: resolves the DOM once, wires every listener to the concern that owns it, and holds those
// concerns — the editing surface, the carets, the editing keys, the find/replace panel, the status bar's pickers, and Markdown's
// format bar.

import type { DomNames, PluginEngineContext, ShortcutWords } from "ne-standard-ui";
import { CodeEditorCarets } from "./code-editor-carets.ts";
import { CodeEditorCompletions } from "./code-editor-completions.ts";
import type { Strings } from "./code-editor-dom.ts";
import { CloseAttribute, ContentClass, CountAttribute, CrLf, DetectedLineEndingAttribute, EncodingAttribute, FindAttribute, HighlightClass, LanguageAttribute, LineEndingAttribute, LineNumbersAttribute, MatchCaseAttribute, NextAttribute, PositionAttribute, PreviousAttribute, RegexAttribute, ReplaceAllAttribute, ReplaceAttribute, ReplaceOneAttribute, ReplaceRowClass, ScrollerClass, SearchAttribute, SearchPanelClass, SearchPartClass, SearchToggleAttribute, ShowSearchButtonAlwaysAttribute, ShowSearchButtonAttribute, StatusBarAttribute, StatusBarClass, StatusPickerClass, TabSizeAttribute, TextClass, ToggleReplaceAttribute, WholeWordAttribute, WrapLinesAttribute } from "./code-editor-dom.ts";
import { CodeEditorEditing } from "./code-editor-editing.ts";
import { CodeEditorFindReplace } from "./code-editor-find-replace.ts";
import { CodeEditorFormatBar } from "./code-editor-format-bar.ts";
import { CodeEditorPictures } from "./code-editor-pictures.ts";
import type { PendingPictures } from "./code-editor-pictures.ts";
import { CodeEditorStatusBar } from "./code-editor-status-bar.ts";
import type { StatusPicker } from "./code-editor-status-bar.ts";
import { CodeEditorSurface } from "./code-editor-surface.ts";
import { LanguageRegistry } from "./languages/index.ts";

type SearchPanelParts = {
    readonly panel: HTMLElement;
    readonly searchToggle: HTMLElement | null;
    readonly findField: HTMLInputElement;
    readonly replaceField: HTMLInputElement;
    readonly replaceRow: HTMLElement;
    readonly expand: HTMLElement | null;
    readonly count: HTMLElement;
    /** The three switches, the framework's toggle buttons. */
    readonly matchCase: HTMLElement | null;
    readonly wholeWord: HTMLElement | null;
    readonly regex: HTMLElement | null;
};

type EditorParts = {
    readonly textarea: HTMLTextAreaElement;
    readonly scroller: HTMLElement;
    readonly content: HTMLElement;
    readonly highlight: HTMLElement;
    /** Null when the field was drawn with its search switched off for good: the renderer leaves the panel out. */
    readonly search: SearchPanelParts | null;
    readonly statusBar: HTMLElement | null;
    readonly position: HTMLElement | null;
    readonly tabSize: StatusPicker | null;
    readonly encoding: StatusPicker | null;
    readonly lineEnding: StatusPicker | null;
    readonly language: StatusPicker | null;
};

export class CodeEditor {
    public readonly root: HTMLElement;
    private readonly surface: CodeEditorSurface;
    private readonly carets: CodeEditorCarets;
    private readonly editing: CodeEditorEditing;
    private readonly completions: CodeEditorCompletions;
    private readonly pictures: CodeEditorPictures;
    private readonly formatBar: CodeEditorFormatBar;
    private readonly findReplace: CodeEditorFindReplace | null;
    private readonly searchToggle: HTMLElement | null;
    private readonly statusBar: CodeEditorStatusBar;
    private readonly readOnlyClass: string;
    private readonly shortcuts: ShortcutWords;
    private language: string;
    private lineNumbers: boolean;
    private wrapLines: boolean;

    /** Whether the root wore the framework's read-only mark when last looked at; the mark is what the editor follows. */
    private readOnly: boolean;

    private constructor(root: HTMLElement, context: PluginEngineContext, parts: EditorParts, pendingPictures: PendingPictures) {
        this.root = root;
        this.language = LanguageRegistry.normalize(root.getAttribute(LanguageAttribute));
        this.lineNumbers = root.hasAttribute(LineNumbersAttribute);
        this.wrapLines = root.hasAttribute(WrapLinesAttribute);
        this.readOnlyClass = context.names.readOnlyClass;
        this.shortcuts = context.shortcuts;
        this.readOnly = root.classList.contains(this.readOnlyClass);

        const strings: Strings = context.strings;

        this.surface = new CodeEditorSurface(
            { root, textarea: parts.textarea, highlight: parts.highlight, position: parts.position },
            strings,
            () => this.language,
            { read: () => this.carets.read(), write: (set, reveal) => this.carets.write(set, reveal), virtualColumns: () => this.carets.primaryPadding },
            fromServer => this.findReplace?.refreshIfOpen(fromServer),
            element => context.states.isInert(element)
        );
        this.surface.renderAll();

        this.carets = new CodeEditorCarets({ root, textarea: parts.textarea, scroller: parts.scroller, content: parts.content }, this.surface, context.observeSize, context.shortcuts);
        this.editing = new CodeEditorEditing(parts.textarea, this.surface, this.carets, context.shortcuts, () => this.language);
        this.completions = new CodeEditorCompletions(
            { root, textarea: parts.textarea, scroller: parts.scroller, content: parts.content },
            context,
            this.surface,
            this.editing,
            this.carets,
            () => this.language
        );

        this.pictures = new CodeEditorPictures({ root, textarea: parts.textarea }, context, this.surface, this.carets, () => this.language, pendingPictures);
        this.formatBar = new CodeEditorFormatBar({ root, textarea: parts.textarea, scroller: parts.scroller, content: parts.content }, context, this.surface, this.carets, () => this.language);

        this.findReplace = parts.search === null
            ? null
            : new CodeEditorFindReplace({ textarea: parts.textarea, scroller: parts.scroller, ...parts.search }, strings, context.names, context.validation, context.shortcuts, this.surface);
        this.searchToggle = parts.search?.searchToggle ?? null;
        this.syncSearchToggle();

        this.statusBar = new CodeEditorStatusBar(
            {
                root,
                textarea: parts.textarea,
                bar: parts.statusBar,
                tabSize: parts.tabSize,
                encoding: parts.encoding,
                lineEnding: parts.lineEnding,
                language: parts.language
            },
            context.values,
            context.properties,
            () => {
                this.settingsChanged();
                // A tab size or a language moves every column the carets are drawn at; not folded into settingsChanged, which fires
                // on any field change and would redraw the carets forever.
                this.carets.queueRender();
            }
        );

        // The selects are drawn editable; a field drawn read-only takes them with it.
        if (this.readOnly)
            this.statusBar.syncReadOnly(true);

        this.surface.writePosition();

        const { textarea, scroller } = parts;

        // The text's keys are its own, Escape among them: it takes away what of the field's own is open, else leaves the text — the
        // keyboard's way out, as Tab indents inside — so a dialog or a drawer around the field never closes on it. So is the find panel's.
        scroller.setAttribute(context.names.ownsKeys, "");
        parts.search?.panel.setAttribute(context.names.ownsKeys, "");

        textarea.addEventListener("beforeinput", domEvent => this.editing.beforeInput(domEvent));
        textarea.addEventListener("input", domEvent => this.surface.nativeInput(domEvent));
        // Completions first, so Ctrl+Space and the open list's own keys never reach the carets or the editing keys below them.
        textarea.addEventListener("keydown", domEvent => {
            this.completions.key(domEvent);
            this.carets.key(domEvent);
            this.formatBar.key(domEvent);
            this.editing.key(domEvent);
        });
        textarea.addEventListener("keyup", () => this.surface.writePosition());
        textarea.addEventListener("click", () => this.surface.writePosition());
        textarea.addEventListener("mousedown", domEvent => this.carets.pointerDown(domEvent));
        textarea.addEventListener("pointerdown", domEvent => this.formatBar.pointerDown(domEvent));
        textarea.addEventListener("compositionstart", () => this.editing.compositionStart());
        textarea.addEventListener("copy", domEvent => this.editing.copy(domEvent));
        textarea.addEventListener("cut", domEvent => this.editing.cut(domEvent));
        // A picture in a Markdown text goes up and comes back as an address; anything else is pasted as text.
        textarea.addEventListener("paste", domEvent => {
            if (!this.pictures.paste(domEvent))
                this.editing.paste(domEvent);
        });
        textarea.addEventListener("input", domEvent => this.completions.textChanged(domEvent));
        textarea.addEventListener("compositionend", domEvent => this.completions.textChanged(domEvent));
        textarea.addEventListener("input", () => this.formatBar.textChanged());
        textarea.addEventListener("blur", () => this.completions.close());
        scroller.addEventListener("scroll", () => this.carets.queueRender(), { passive: true });
        scroller.addEventListener("scroll", () => this.completions.scrolled(), { passive: true });
        scroller.addEventListener("scroll", () => this.formatBar.scrolled(), { passive: true });
        root.addEventListener("keydown", domEvent => this.rootKey(domEvent));

        // Over the whole field, so a picture let go on the gutter or the bar still lands, at the caret.
        root.addEventListener("dragenter", domEvent => this.pictures.dragOver(domEvent));
        root.addEventListener("dragover", domEvent => this.pictures.dragOver(domEvent));
        root.addEventListener("dragleave", domEvent => this.pictures.dragLeave(domEvent));
        root.addEventListener("drop", domEvent => this.pictures.drop(domEvent));

        // A press on the panel's or the bar's own ground (the count, the position, the air between parts) would drop the focus to
        // the page, and Ctrl+F with it.
        for (const ground of [parts.search?.panel, parts.statusBar])
            ground?.addEventListener("mousedown", domEvent => this.groundPressed(domEvent));

        if (this.findReplace !== null && parts.search !== null)
            this.wireSearch(this.findReplace, parts.search, context.names);
    }

    private wireSearch(findReplace: CodeEditorFindReplace, search: SearchPanelParts, names: DomNames): void {
        const { panel, findField, replaceField } = search;

        findField.addEventListener("input", () => findReplace.search(false, true));
        findField.addEventListener("keydown", domEvent => findReplace.findFieldKey(domEvent));
        replaceField.addEventListener("keydown", domEvent => findReplace.replaceFieldKey(domEvent));

        // The switches are the framework's toggle buttons: a press flips them and says so with a change, and the matches follow.
        for (const button of [search.matchCase, search.wholeWord, search.regex])
            button?.addEventListener("change", () => findReplace.search(false, true));

        search.searchToggle?.addEventListener("click", () => {
            if (!this.searchEnabled || this.surface.isFieldInert)
                return;

            if (findReplace.isOpen)
                findReplace.close(true);
            else
                findReplace.open(false);
        });
        search.expand?.addEventListener("click", () => findReplace.toggleReplace());
        panelButton(panel, PreviousAttribute, names)?.addEventListener("click", () => findReplace.step(-1));
        panelButton(panel, NextAttribute, names)?.addEventListener("click", () => findReplace.step(1));
        panelButton(panel, CloseAttribute, names)?.addEventListener("click", () => findReplace.close(true));
        panelButton(panel, ReplaceOneAttribute, names)?.addEventListener("click", () => findReplace.replaceOne());
        panelButton(panel, ReplaceAllAttribute, names)?.addEventListener("click", () => findReplace.replaceEvery());
    }

    /** Keeps the focus in the field when a press lands outside every part that takes it. */
    private groundPressed(domEvent: MouseEvent): void {
        const onPart = domEvent.target instanceof Element && domEvent.target.closest(`.${SearchPartClass}, .${StatusPickerClass}`) !== null;

        if (!onPart && this.root.contains(document.activeElement))
            domEvent.preventDefault();
    }

    /** Wires a root the renderer wrote; null when the markup is not the renderer's. */
    public static create(root: HTMLElement, context: PluginEngineContext, pendingPictures: PendingPictures): CodeEditor | null {
        const textarea = root.querySelector<HTMLTextAreaElement>(`textarea.${TextClass}`);
        const scroller = root.querySelector<HTMLElement>(`.${ScrollerClass}`);
        const content = root.querySelector<HTMLElement>(`.${ContentClass}`);
        const highlight = root.querySelector<HTMLElement>(`.${HighlightClass}`);

        if (textarea === null || scroller === null || content === null || highlight === null)
            return null;

        return new CodeEditor(root, context, {
            textarea,
            scroller,
            content,
            highlight,
            search: searchPanel(root, context.names),
            statusBar: root.querySelector<HTMLElement>(`.${StatusBarClass}`),
            position: root.querySelector<HTMLElement>(`[${PositionAttribute}]`),
            tabSize: statusPicker(root, TabSizeAttribute, context.names),
            encoding: statusPicker(root, EncodingAttribute, context.names),
            lineEnding: statusPicker(root, LineEndingAttribute, context.names),
            language: statusPicker(root, LanguageAttribute, context.names)
        }, pendingPictures);
    }

    public get languageId(): string {
        return this.language;
    }

    public get connected(): boolean {
        return this.root.isConnected;
    }

    /** The page's words changed: what the editor wrote itself, unmarked, is written again. */
    public wordsChanged(): void {
        this.findReplace?.wordsChanged();
        this.formatBar.wordsChanged();
    }

    /** Lets go of what would outlive the root: the watches and open popups on it. Called once the root has left the page. */
    public dispose(): void {
        this.completions.close();
        this.formatBar.close();
        this.carets.dispose();
    }

    /** The root is back on the page: the watches dispose let go are taken up again; its listeners never left it. */
    public revive(): void {
        this.carets.watchSize();
    }

    /** A setting the server pushed: the pickers show it, and the carets are drawn again, since a tab size moves their columns. */
    public syncPickers(): void {
        this.statusBar.syncPickers();
        this.carets.queueRender();
    }

    /** The document's selection moved: the position follows it, carets the textarea moved away from are let go, a completion
     *  list the caret moved out from under closes, and the format bar follows the words selected. */
    public selectionChanged(): void {
        this.carets.selectionChanged();
        this.surface.writePosition();
        this.completions.selectionChanged();
        this.formatBar.selectionChanged();
    }

    /** The root's read-only mark flipped: the pickers, the extra carets and the replace row's keyboard follow; an open list is the framework's to close. */
    public readOnlyChanged(): void {
        const readOnly = this.root.classList.contains(this.readOnlyClass);

        if (readOnly === this.readOnly)
            return;

        this.readOnly = readOnly;
        this.statusBar.syncReadOnly(readOnly);

        if (readOnly)
            this.findReplace?.replaceHidden();

        this.settingsChanged();
    }

    /** The root's or an ancestor's disabled, loading or inert mark moved: an inert field closes any open panel, list or format bar of its own. */
    public inertChanged(): void {
        if (!this.surface.isFieldInert)
            return;

        this.carets.collapse();
        this.completions.close();
        this.formatBar.close();

        if (this.findReplace?.isOpen === true)
            this.findReplace.close(this.findReplace.holdsFocus);
    }

    /** The language or a switch may have been patched; anything else the observer reports is this editor's own writing. */
    public settingsChanged(): void {
        const language = LanguageRegistry.normalize(this.root.getAttribute(LanguageAttribute));
        const lineNumbers = this.root.hasAttribute(LineNumbersAttribute);
        const wrapLines = this.root.hasAttribute(WrapLinesAttribute);

        // The bar reads its selects again whatever the language did: the same attach carries a new tab size, encoding or ending.
        this.statusBar.syncPickers();
        this.carets.settingsChanged();
        this.completions.settingsChanged();

        if (lineNumbers !== this.lineNumbers || wrapLines !== this.wrapLines) {
            this.lineNumbers = lineNumbers;
            this.wrapLines = wrapLines;
            this.carets.queueRender();
        }

        // Search switched off takes the open panel with it, and the keyboard in it back to the text.
        if (!this.searchEnabled && this.findReplace?.isOpen === true)
            this.findReplace.close(this.findReplace.holdsFocus);

        this.syncSearchToggle();

        if (!this.root.hasAttribute(StatusBarAttribute))
            this.statusBar.barHidden();

        if (language !== this.language) {
            this.language = language;
            this.reload();
        }

        // After the language: a field that left Markdown, or turned the bar off, takes it away.
        this.formatBar.settingsChanged();
    }

    /** Reads the whole text again under the language the id now names; the words completions offered were the old language's. */
    public reload(): void {
        this.completions.close();
        this.surface.setLanguage();
        this.findReplace?.search(true, false);
    }

    /**
     * The server pushed a value; refreshes the line-ending display from the text it carries. A single-line value says nothing about
     * its ending, so the field keeps what it had rather than guess.
     */
    public refresh(pushed: unknown): void {
        if (typeof pushed === "string" && pushed.includes("\n")) {
            const ending = pushed.includes("\r\n") ? CrLf : "lf";

            this.root.setAttribute(DetectedLineEndingAttribute, ending);
            this.statusBar.showDetectedEnding(ending);
        }

        this.completions.close();
        this.formatBar.close();

        // Carets stand in the text they were placed in; another text lets them go.
        if (this.surface.textPushed())
            this.carets.collapse();
    }

    private syncSearchToggle(): void {
        if (this.searchToggle === null)
            return;

        this.searchToggle.hidden = !(this.searchEnabled && this.root.hasAttribute(ShowSearchButtonAttribute));
        this.searchToggle.toggleAttribute(ShowSearchButtonAlwaysAttribute, this.root.hasAttribute(ShowSearchButtonAlwaysAttribute));
    }

    private get searchEnabled(): boolean {
        return this.root.hasAttribute(SearchAttribute);
    }

    private rootKey(domEvent: KeyboardEvent): void {
        if (domEvent.defaultPrevented || this.shortcuts.isComposing(domEvent) || this.surface.isFieldInert)
            return;

        const findReplace = this.findReplace;
        // As the framework matches a chord: by the key's place, not its letter — under another layout Ctrl+F arrives as the letter that
        // layout puts there — every modifier exact, Ctrl answering ⌘ on macOS.
        const chord = (shortcut: string): boolean => this.shortcuts.matches(domEvent, shortcut);

        if (chord("Ctrl+F") && this.searchEnabled && findReplace !== null) {
            domEvent.preventDefault();
            findReplace.open(false);
        }
        else if (chord("Ctrl+H") && this.searchEnabled && findReplace !== null) {
            domEvent.preventDefault();
            findReplace.open(true);
        }
        else if (chord("Ctrl+S")) {
            domEvent.preventDefault();
            this.surface.save();
        }
        else if (domEvent.key === "Escape" && findReplace?.isOpen === true) {
            domEvent.preventDefault();
            findReplace.close(true);
        }
        else if ((chord("F3") || chord("Shift+F3")) && findReplace?.isOpen === true) {
            domEvent.preventDefault();
            findReplace.step(domEvent.shiftKey ? -1 : 1);
        }
    }
}

/** The find panel's parts the renderer drew; null when it left the panel out, or drew it incomplete. */
function searchPanel(root: HTMLElement, names: DomNames): SearchPanelParts | null {
    const panel = root.querySelector<HTMLElement>(`.${SearchPanelClass}`);
    const findField = root.querySelector<HTMLInputElement>(`[${FindAttribute}] input`);
    const replaceField = root.querySelector<HTMLInputElement>(`[${ReplaceAttribute}] input`);
    const replaceRow = root.querySelector<HTMLElement>(`.${ReplaceRowClass}`);
    const count = root.querySelector<HTMLElement>(`[${CountAttribute}]`);

    if (panel === null || findField === null || replaceField === null || replaceRow === null || count === null)
        return null;

    return {
        panel,
        searchToggle: findSearchToggle(root),
        findField,
        replaceField,
        replaceRow,
        expand: panelButton(panel, ToggleReplaceAttribute, names),
        count,
        matchCase: panelButton(panel, MatchCaseAttribute, names),
        wholeWord: panelButton(panel, WholeWordAttribute, names),
        regex: panelButton(panel, RegexAttribute, names)
    };
}

/** Finds the header search toggle inline on `root`, or in the active field-expand modal header if `ExpandFieldEffect` ran ahead of `CodeEditor`. */
function findSearchToggle(root: HTMLElement): HTMLElement | null {
    const inline = root.querySelector<HTMLElement>(`[${SearchToggleAttribute}]`);

    if (inline !== null)
        return inline;

    const body = root.parentElement;

    if (body !== null && body !== undefined && body.childElementCount === 1 && typeof body.closest === "function" && body.closest("dialog") !== null)
        return body.previousElementSibling?.querySelector<HTMLElement>(`[${SearchToggleAttribute}]`) ?? null;

    return null;
}

/** The framework's button inside one of the find panel's parts, which the renderer carries under an attribute each. */
function panelButton(panel: HTMLElement, attribute: string, names: DomNames): HTMLElement | null {
    return panel.querySelector<HTMLElement>(`[${attribute}] > .${names.buttonClass}`);
}

/** A status bar picker the renderer drew: the hidden carrier under its attribute, and the framework's select beside it. */
function statusPicker(root: HTMLElement, attribute: string, names: DomNames): StatusPicker | null {
    const carrier = root.querySelector<HTMLInputElement>(`input[${attribute}]`);
    const select = carrier?.parentElement?.querySelector<HTMLElement>(`.${names.selectClass}`) ?? null;

    return carrier === null || select === null ? null : { carrier, select };
}
