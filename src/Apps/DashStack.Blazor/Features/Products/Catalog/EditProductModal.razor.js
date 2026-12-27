const FOCUSABLE_SELECTOR = [
    'a[href]',
    'button:not(:disabled)',
    'input:not(:disabled):not([type="hidden"])',
    'select:not(:disabled)',
    'textarea:not(:disabled)',
    '[tabindex]:not([tabindex="-1"])'
].join(', ');

const activeTraps = new Map();

function getFocusableElements(container) {
    return Array.from(container.querySelectorAll(FOCUSABLE_SELECTOR))
        .filter((element) => element.getClientRects().length > 0);
}

export function activateFocusTrap(trapId, dialogElement) {
    if (!dialogElement) {
        return;
    }

    const existing = activeTraps.get(trapId);
    if (existing && existing.dialogElement === dialogElement) {
        return;
    }

    if (existing) {
        deactivateFocusTrap(trapId, false);
    }

    const activeElement = document.activeElement;
    const previousFocus = activeElement instanceof HTMLElement && !dialogElement.contains(activeElement)
        ? activeElement
        : null;

    const handleKeyDown = (event) => {
        if (event.key !== 'Tab' || !activeTraps.has(trapId) || !dialogElement.isConnected) {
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
        const current = document.activeElement;

        if (event.shiftKey) {
            if (current === first || current === dialogElement || !dialogElement.contains(current)) {
                event.preventDefault();
                last.focus();
            }
        } else if (current === last || !dialogElement.contains(current)) {
            event.preventDefault();
            first.focus();
        }
    };

    document.addEventListener('keydown', handleKeyDown);
    activeTraps.set(trapId, { dialogElement, handleKeyDown, previousFocus });

    focusFirstInputOrDialog(dialogElement);
}

export function focusDialog(dialogElement) {
    if (dialogElement && dialogElement.isConnected) {
        dialogElement.focus();
    }
}

export function focusFirstInputOrDialog(dialogElement) {
    if (!dialogElement || !dialogElement.isConnected) {
        return;
    }

    const focusables = getFocusableElements(dialogElement);
    const initialTarget = focusables.find((element) =>
        element.matches('input, select, textarea')) ?? focusables[0] ?? dialogElement;
    initialTarget.focus();
}

export function deactivateFocusTrap(trapId, restoreFocus) {
    const trap = activeTraps.get(trapId);
    if (!trap) {
        return;
    }

    document.removeEventListener('keydown', trap.handleKeyDown);
    activeTraps.delete(trapId);

    if (restoreFocus && trap.previousFocus && document.contains(trap.previousFocus)) {
        trap.previousFocus.focus();
    }
}
