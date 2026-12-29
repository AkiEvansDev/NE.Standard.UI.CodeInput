import "./styles/ui-code-input.less";
import "./styles/ui-markdown.less";
import { CodeInputEngine, readCodeValue } from "./code-input-engine.ts";
import { ImageUploadEvent } from "./code-editor-dom.ts";
import type { PictureUploadDetail } from "./code-editor-pictures.ts";
import { completionsRegistry } from "./completions-registry.ts";
import { frameworkApi } from "./framework-api.ts";
import { languages } from "./languages/index.ts";
import { MarkdownDisplayEngine } from "./markdown-display-engine.ts";
import { installPackageApi } from "./package-api.ts";

// The languages and the completion sources first, so a package's registration is in place before the first field is drawn.
installPackageApi(languages, completionsRegistry);

const api = frameworkApi();

// Ctrl+S, raised by the engine on the textarea after a `change`; the command waits for that value, so OnSave sees what was typed.
// The field's own: a component around it hears none of its saves.
api.registerEvent<CustomEvent<{ reason?: string }>>("code-save", {
    settlesValue: true,
    submitsForm: true,
    ownTarget: true,
    dynamicParameters: context => [...context.dynamicParameters, context.domEvent.detail?.reason ?? ""]
});
// A pasted or dropped picture has gone up: the command's keys are its selection and file name; completion and InsertImageEffect are handled per runtime.
api.registerEvent<CustomEvent<PictureUploadDetail>>(ImageUploadEvent, {
    ownTarget: true,
    dynamicParameters: context => [...context.dynamicParameters, ...(context.domEvent.detail?.keys ?? [])]
});
// The textarea holds every line break as LF; the value goes out with the ending the status bar shows — chosen, or the one it came with.
api.registerValueReader({ kind: "code", read: element => readCodeValue(element) });
api.registerConverter("code-tab-size", value => (typeof value === "number" && Number.isInteger(value) && value >= 1 && value <= 8 ? String(value) : "4"));
api.registerConverter("code-encoding", value => (typeof value === "string" && value.trim().length > 0 ? value : "utf-8"));
api.registerConverter("code-language", value => (typeof value === "string" && value.trim().length > 0 ? value.trim() : "plain-text"));
api.registerConverter("code-search-button", value => (value === 1 || value === 2 || value === "Touch" || value === "Always" || value === "touch" || value === "always" ? "" : null));
api.registerConverter("code-search-button-always", value => (value === 2 || value === "Always" || value === "always" ? "" : null));

// Gated separately so views with only Markdown displays never boot CodeInputEngine and vice versa.
api.registerEngine(context => new CodeInputEngine(context), { componentTypes: ["codeinput.input.code"] });
api.registerEngine(context => new MarkdownDisplayEngine(context), { componentTypes: ["codeinput.display.markdown"] });
