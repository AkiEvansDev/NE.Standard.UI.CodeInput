import type { Motion } from "ne-standard-ui";

const HeightTransitionProperties = new Set(["block-size", "height", "max-height", "grid-template-rows"]);
const DetailsTransitionSettleBufferMs = 16;

/**
 * Resolves once any running ancestor CSS height or `block-size` transition containing `element` finishes —
 * covering both regular DOM transitions (`doc.getAnimations()`) and Chromium's UA-shadow `<details>::details-content`
 * opening transition (which Blink omits from `getAnimations()`, exposing `blockSize < 2px` and `transitionDuration > 0`
 * on `getComputedStyle(details, "::details-content")` during initial reveal). Returns `null` when no height transition is active.
 */
export function awaitAncestorHeightTransition(element: Element, motion?: Pick<Motion, "prefersReducedMotion">): Promise<void> | null {
    const doc = element.ownerDocument;
    const view = doc?.defaultView ?? (typeof window !== "undefined" ? window : null);

    if (motion !== undefined ? motion.prefersReducedMotion() : (view !== null && typeof view.matchMedia === "function" && view.matchMedia("(prefers-reduced-motion: reduce)").matches))
        return null;

    const waits: Promise<unknown>[] = [];

    if (doc !== null && doc !== undefined && typeof doc.getAnimations === "function") {
        for (const animation of doc.getAnimations()) {
            if (animation.playState !== "running")
                continue;

            const property = (animation as Partial<CSSTransition>).transitionProperty;

            if (property === undefined || !HeightTransitionProperties.has(property))
                continue;

            const target = (animation.effect as Partial<KeyframeEffect> | null | undefined)?.target;

            if (target !== null && target !== undefined && target !== element && typeof target.contains === "function" && target.contains(element))
                waits.push(animation.finished);
        }
    }

    const detailsWaitMs = readOpeningDetailsTransitionMs(element);

    if (detailsWaitMs > 0) {
        waits.push(new Promise<void>(resolve => {
            setTimeout(resolve, detailsWaitMs + DetailsTransitionSettleBufferMs);
        }));
    }

    if (waits.length === 0)
        return null;

    return Promise.allSettled(waits).then(() => undefined);
}

function readOpeningDetailsTransitionMs(element: Element): number {
    const view = element.ownerDocument?.defaultView ?? (typeof window !== "undefined" ? window : null);

    if (view === null || typeof view.getComputedStyle !== "function")
        return 0;

    let longestMs = 0;

    for (let current = element.parentElement; current !== null && current !== undefined; current = current.parentElement) {
        if (current.tagName?.toUpperCase() !== "DETAILS" || !current.hasAttribute("open"))
            continue;

        const pseudo = view.getComputedStyle(current, "::details-content");
        const blockSize = Number.parseFloat(pseudo.blockSize ?? "");

        if (!Number.isFinite(blockSize) || blockSize >= 2)
            continue;

        longestMs = Math.max(longestMs, parseBlockSizeTransitionMs(pseudo));
    }

    return longestMs;
}

function parseBlockSizeTransitionMs(style: CSSStyleDeclaration): number {
    const properties = (style.transitionProperty || "").split(",").map(part => part.trim());
    const durations = (style.transitionDuration || "").split(",").map(parseTimeMs);
    const delays = (style.transitionDelay || "").split(",").map(parseTimeMs);

    if (durations.length === 0)
        return 0;

    let maxMs = 0;

    for (let index = 0; index < properties.length; index++) {
        const property = properties[index];

        if (property !== "block-size" && property !== "height" && property !== "all")
            continue;

        const duration = durations[index % durations.length] ?? 0;
        const delay = delays.length > 0 ? (delays[index % delays.length] ?? 0) : 0;

        if (duration > 0)
            maxMs = Math.max(maxMs, Math.max(0, duration + delay));
    }

    return maxMs;
}

function parseTimeMs(raw: string): number {
    const trimmed = raw.trim();

    if (trimmed.endsWith("ms")) {
        const parsed = Number.parseFloat(trimmed.slice(0, -2));

        return Number.isFinite(parsed) ? parsed : 0;
    }

    if (trimmed.endsWith("s")) {
        const parsed = Number.parseFloat(trimmed.slice(0, -1));

        return Number.isFinite(parsed) ? parsed * 1000 : 0;
    }

    return 0;
}
