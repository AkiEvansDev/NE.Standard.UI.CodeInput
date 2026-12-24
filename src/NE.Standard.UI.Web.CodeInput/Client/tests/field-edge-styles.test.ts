// The code field's focus edge, read back from its compiled stylesheet: the box draws its border and outer halo via `.ui-field-box`,
// and the scroller sits inside the field's padding box (`overflow: hidden`) without an inner inset clip.

import assert from "node:assert/strict";
import { readFileSync } from "node:fs";
import { dirname, resolve } from "node:path";
import test from "node:test";
import { fileURLToPath } from "node:url";
import less from "less";

const here = dirname(fileURLToPath(import.meta.url));
const source = resolve(here, "../src/styles/ui-code-input.less");
const css = (await less.render(readFileSync(source, "utf8"), { filename: source })).css;

// The focus edge the framework gives a field's box, compiled from the same contract the stylesheet imports.
const fieldEdge = (await less.render(`@import (reference) "../../plugin/ne-standard-ui.less";\n.probe { .ui-field-edge-active(); }`, { filename: source })).css;

function declaration(rules: string, selector: string, property: string): string | undefined {
    for (const match of rules.matchAll(/([^{}]+)\{([^{}]*)\}/g)) {
        if (match[1].trim() !== selector)
            continue;

        const value = new RegExp(`(?:^|;)\\s*${property}: ([^;]+);`).exec(match[2])?.[1];
        if (value)
            return value;
    }

    return undefined;
}

test("the field box clips its inner layers at its border while its active edge draws an outer halo", () => {
    assert.equal(declaration(css, ".ui-code-input__field", "overflow"), "hidden");
    assert.equal(declaration(css, ":where(.ui-code-input.ui-input--filled) > .ui-code-input__field", "border-color"), "var(--ui-color-border)");
    assert.equal(
        declaration(css, ".ui-code-input.ui-input--filled", "--ui-popup-ground"),
        "color-mix(in srgb, var(--ui-color-on-surface) var(--ui-field-ground-share, var(--ui-field-rest-share, 8%)), var(--ui-surface-fill, var(--ui-color-background)))"
    );
    assert.match(declaration(css, ".ui-code-input:not(.ui-input--underline) > .ui-code-input__field", "border-radius") ?? "", /var\(--ui-radius-card\)/);
    assert.equal(declaration(css, ".ui-code-input__scroller", "clip-path"), undefined);
    assert.equal(declaration(fieldEdge, ".probe", "border-color"), "var(--ui-mark-field)");
    assert.equal(declaration(fieldEdge, ".probe", "box-shadow"), undefined);
});

test("status-bar pickers lift under keyboard focus as under pointer hover and suppress the browser outline", () => {
    assert.doesNotMatch(css, /--ui-field-hover/);
    const focused = declaration(css, ".ui-code-input__status-picker > .ui-select:not(.ui-disabled):not(.ui-readonly):not([data-ui-select-locked]) > .ui-select__trigger:is([aria-expanded=\"true\"], :focus-visible:not([data-ui-pointer-focus]))", "background");
    const outline = declaration(css, ".ui-code-input__status-picker > .ui-select:not(.ui-disabled):not(.ui-readonly):not([data-ui-select-locked]) > .ui-select__trigger:focus-visible:not([data-ui-pointer-focus])", "outline");

    assert.equal(focused, "var(--ui-wash-hover)");
    assert.equal(outline, "none");
});

test("search toggle respects [hidden], hides on fine-pointer hover devices unless Always is set, and scales its glyph via its host", () => {
    assert.equal(declaration(css, ".ui-code-input__search-toggle[hidden]", "display"), "none");
    assert.equal(declaration(css, ".ui-code-input__search-toggle", "padding"), undefined);
    assert.match(css, /\.ui-code-input__search-toggle::before \{[^}]*font-size: var\(--ui-header-action-glyph, 1rem\);/);
    assert.match(css, /@media \(hover: hover\) and \(pointer: fine\) \{\s*\.ui-code-input__search-toggle:not\(\[data-ui-code-search-button-always\]\) \{\s*display: none;\s*\}\s*\}/);
});

test("scroll fade isolates the scroller, uses ground gradients without a mask, suppresses bottom fade with a status bar, and disables horizontal fade when wrapping", () => {
    assert.equal(declaration(css, ".ui-code-input__scroller", "isolation"), "isolate");
    assert.equal(declaration(css, ".ui-code-input__scroller", "mask-image"), undefined);
    assert.match(css, /\.ui-code-input\[data-ui-code-scroll-fade\] \.ui-code-input__scroller \{\s*scroll-timeline: --ui-code-y y, --ui-code-x x;\s*\}/);
    assert.match(css, /\.ui-code-input\[data-ui-code-scroll-fade\] \.ui-code-input__scroller::before \{[\s\S]*?top: 0;[\s\S]*?background: linear-gradient\(to bottom, var\(--ui-code-ground\), transparent\);[\s\S]*?animation-name: ui-scroll-edge-start;/);
    assert.match(css, /\.ui-code-input\[data-ui-code-scroll-fade\]:not\(\[data-ui-code-status\]\) \.ui-code-input__scroller::after \{[\s\S]*?bottom: 0;[\s\S]*?background: linear-gradient\(to top, var\(--ui-code-ground\), transparent\);[\s\S]*?animation-name: ui-scroll-edge-end;/);
    assert.match(css, /\.ui-code-input\[data-ui-code-scroll-fade\]:not\(\[data-ui-code-wrap\]\) \.ui-code-input__content::before \{[\s\S]*?left: 0;[\s\S]*?background: linear-gradient\(to right, var\(--ui-code-ground\), transparent\);[\s\S]*?animation-name: ui-scroll-edge-start;/);
    assert.match(css, /\.ui-code-input\[data-ui-code-scroll-fade\]\[data-ui-code-line-numbers\]:not\(\[data-ui-code-wrap\]\) \.ui-code-input__content::before \{\s*left: var\(--ui-code-gutter\);\s*\}/);
    assert.match(css, /\.ui-code-input\[data-ui-code-scroll-fade\]:not\(\[data-ui-code-wrap\]\) \.ui-code-input__content::after \{[\s\S]*?right: 0;[\s\S]*?background: linear-gradient\(to left, var\(--ui-code-ground\), transparent\);[\s\S]*?animation-name: ui-scroll-edge-end;/);
    assert.match(css, /@media \(prefers-reduced-motion: reduce\) \{\s*\.ui-code-input__scroller::before,\s*\.ui-code-input__content::before,\s*\.ui-code-input__completions::before,\s*\.ui-code-input__heading-menu::before,\s*\.ui-code-input__scroller::after,\s*\.ui-code-input__content::after,\s*\.ui-code-input__completions::after,\s*\.ui-code-input__heading-menu::after \{\s*animation-duration: auto !important;\s*\}\s*\}/);
});

test("the field box adds its top and bottom borders to its row height, and absolute probes/anchors pin to (0, 0) so static block placement never inflates scrollHeight", () => {
    const height = declaration(css, ".ui-code-input__field", "height") ?? "";

    assert.match(height, /\+\s*var\(--ui-field-top-edge,\s*var\(--ui-border-width,\s*1px\)\)\s*\+\s*var\(--ui-border-width,\s*1px\)\)$/);

    for (const selector of [".ui-code-input__carets-probe", ".ui-code-input__completions-anchor", ".ui-code-input__format-anchor"]) {
        assert.equal(declaration(css, selector, "position"), "absolute");
        assert.equal(declaration(css, selector, "top"), "0");
        assert.equal(declaration(css, selector, "left"), "0");
    }
});
