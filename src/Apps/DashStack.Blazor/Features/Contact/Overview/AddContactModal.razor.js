const activeModals = new Map();

const FOCUSABLE_SELECTOR = [
    "a[href]",
    "button:not([disabled])",
    "input:not([disabled]):not([type=\"hidden\"])",
    "select:not([disabled])",
    "textarea:not([disabled])",
    "[tabindex]:not([tabindex=\"-1\"]):not([disabled])"
].join(",");

function getFocusableElements(dialogElement) {
    return Array.from(dialogElement.querySelectorAll(FOCUSABLE_SELECTOR))
        .filter((element) => element.getAttribute("aria-hidden") !== "true");
}

function removeModalState(instanceId, restoreFocus) {
    const state = activeModals.get(instanceId);
    if (!state) {
        return;
    }

    activeModals.delete(instanceId);
    document.removeEventListener("keydown", state.onKeyDown, true);

    if (restoreFocus &&
        state.previouslyFocused &&
        state.previouslyFocused.isConnected &&
        typeof state.previouslyFocused.focus === "function") {
        state.previouslyFocused.focus();
    }
}

export function activate(instanceId, dialogElement, initialFocusElement) {
    if (!dialogElement) {
        return;
    }

    removeModalState(instanceId, false);

    const previouslyFocused = document.activeElement instanceof HTMLElement
        ? document.activeElement
        : null;

    const onKeyDown = (event) => {
        if (event.key !== "Tab") {
            return;
        }

        const focusables = getFocusableElements(dialogElement);
        if (focusables.length === 0) {
            event.preventDefault();
            dialogElement.focus();
            return;
        }

        const first = focusables[0];
        const last = focusables[focusables.length - 1];
        const active = document.activeElement;

        if (!dialogElement.contains(active)) {
            event.preventDefault();
            (event.shiftKey ? last : first).focus();
        } else if (event.shiftKey && (active === first || active === dialogElement)) {
            event.preventDefault();
            last.focus();
        } else if (!event.shiftKey && active === last) {
            event.preventDefault();
            first.focus();
        }
    };

    document.addEventListener("keydown", onKeyDown, true);
    activeModals.set(instanceId, { dialogElement, previouslyFocused, onKeyDown });

    const focusTarget = initialFocusElement && typeof initialFocusElement.focus === "function"
        ? initialFocusElement
        : getFocusableElements(dialogElement)[0] ?? dialogElement;

    if (focusTarget && typeof focusTarget.focus === "function") {
        focusTarget.focus();
    }
}

export function deactivate(instanceId) {
    removeModalState(instanceId, true);
}
