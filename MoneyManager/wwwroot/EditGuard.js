// Text and number inputs can still have focus when the user reloads or goes back.
// Blazor receives their change event only when the edit is committed.
(() => {
    const initialValues = new WeakMap();
    document.addEventListener("focusin", ({ target }) => {
        if (target.matches("[data-edit-guard] input:is([type=text], [type=number], :not([type]))"))
            initialValues.set(target, target.value);
    });

    const hasUncommittedInput = () => {
        const input = document.activeElement;
        return initialValues.has(input) && input.value !== initialValues.get(input);
    };

    window.editGuard = {
        hasUncommittedInput,
        hasPendingChanges: () => hasUncommittedInput() || !!document.querySelector("[data-edit-guard][data-unsaved]")
    };

    window.addEventListener("beforeunload", event => {
        if (hasUncommittedInput()) {
            event.preventDefault();
            event.returnValue = true;
        }
    });
})();
