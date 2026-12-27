let activeState = null;

const focusableSelector =
    'a[href], button:not([disabled]), textarea:not([disabled]), input:not([disabled]):not([type="hidden"]), select:not([disabled]), [tabindex]:not([tabindex="-1"])';

export function activate(dialog, initialFocus) {
    deactivate();

    if (!dialog) {
        return;
    }

    const previouslyFocused =
        document.activeElement instanceof HTMLElement && !dialog.contains(document.activeElement)
            ? document.activeElement
            : null;

    const onKeyDown = (event) => {
        if (event.key !== "Tab") {
            return;
        }

        const focusable = Array.from(dialog.querySelectorAll(focusableSelector))
            .filter((el) => el instanceof HTMLElement && el.offsetParent !== null);

        if (focusable.length === 0) {
            event.preventDefault();
            dialog.focus({ preventScroll: true });
            return;
        }

        const first = focusable[0];
        const last = focusable[focusable.length - 1];
        const active = document.activeElement;

        if (event.shiftKey) {
            if (active === first || !dialog.contains(active)) {
                event.preventDefault();
                last.focus({ preventScroll: true });
            }
        } else if (active === last || !dialog.contains(active)) {
            event.preventDefault();
            first.focus({ preventScroll: true });
        }
    };

    document.addEventListener("keydown", onKeyDown);
    activeState = { previouslyFocused, onKeyDown };

    const target = initialFocus && initialFocus.isConnected ? initialFocus : dialog;
    target.focus({ preventScroll: true });
}

export function deactivate() {
    if (!activeState) {
        return;
    }

    const { previouslyFocused, onKeyDown } = activeState;
    activeState = null;
    document.removeEventListener("keydown", onKeyDown);

    if (previouslyFocused && previouslyFocused.isConnected) {
        previouslyFocused.focus({ preventScroll: true });
    }
}
