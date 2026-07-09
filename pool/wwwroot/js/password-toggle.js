window.PoolPasswordToggle = (function () {
    function createToggleButton() {
        const button = document.createElement("button");
        button.type = "button";
        button.className = "btn btn-outline-secondary password-toggle-btn";
        button.setAttribute("aria-label", "نمایش رمز عبور");
        button.setAttribute("aria-pressed", "false");
        button.tabIndex = -1;
        button.innerHTML = '<i class="bi bi-eye" aria-hidden="true"></i>';
        return button;
    }

    function setVisible(input, button, visible) {
        input.type = visible ? "text" : "password";
        button.setAttribute("aria-label", visible ? "مخفی کردن رمز عبور" : "نمایش رمز عبور");
        button.setAttribute("aria-pressed", visible ? "true" : "false");
        button.innerHTML = visible
            ? '<i class="bi bi-eye-slash" aria-hidden="true"></i>'
            : '<i class="bi bi-eye" aria-hidden="true"></i>';
    }

    function enhance(input) {
        if (!input || input.dataset.pwToggleEnhanced === "1" || input.dataset.pwToggleSkip === "1")
            return;

        let group = input.closest(".input-group");
        if (!group) {
            group = document.createElement("div");
            group.className = "input-group password-input-group";
            input.parentNode.insertBefore(group, input);
            group.appendChild(input);
        } else {
            group.classList.add("password-input-group");
        }

        if (group.querySelector(".password-toggle-btn"))
            return;

        const button = createToggleButton();
        group.appendChild(button);
        input.dataset.pwToggleEnhanced = "1";

        button.addEventListener("click", function () {
            setVisible(input, button, input.type === "password");
            input.focus();
        });
    }

    function init(root) {
        const scope = root || document;
        scope.querySelectorAll('input[type="password"]').forEach(enhance);
    }

    document.addEventListener("DOMContentLoaded", function () {
        init();
    });

    return { init, enhance };
})();
