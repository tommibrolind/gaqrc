"use strict";

const byId = (id) => document.getElementById(id);
const appWindow = byId("app-window");
const form = byId("network-form");
const ssid = byId("ssid");
const password = byId("password");
const security = byId("security");
const hiddenNetwork = byId("hidden-network");
const passwordToggle = byId("toggle-password");
const save = byId("save");
const menuSave = byId("menu-save");
const status = byId("status");
const canvas = byId("qr-code");
const utf8 = new TextEncoder();
const ssidLimit = 32;

function escapeWifiField(value) {
    return value.replace(/[\\;,":]/g, "\\$&");
}

function wifiPayload() {
    const type = security.value;
    const name = escapeWifiField(ssid.value);
    const key = type === "nopass" ? "" : `P:${escapeWifiField(password.value)};`;
    const hidden = hiddenNetwork.checked ? "H:true;" : "";
    return `WIFI:T:${type};S:${name};${key}${hidden};`;
}

function drawQr(qr) {
    const quietZone = 4;
    const size = qr.size + quietZone * 2;
    const scale = Math.ceil(960 / size);
    canvas.width = canvas.height = size * scale;
    const ctx = canvas.getContext("2d", { alpha: false });
    ctx.fillStyle = "#fff";
    ctx.fillRect(0, 0, canvas.width, canvas.height);
    ctx.fillStyle = "#000";

    for (let y = 0; y < qr.size; y += 1) {
        for (let x = 0; x < qr.size; x += 1) {
            if (qr.getModule(x, y)) {
                ctx.fillRect((x + quietZone) * scale, (y + quietZone) * scale, scale, scale);
            }
        }
    }
}

function showPlaceholder(message, detail, statusText) {
    canvas.width = canvas.height = 1;
    setPreviewReady(false);
    byId("preview-message").textContent = message;
    byId("preview-detail").textContent = detail;
    status.textContent = statusText;
}

function setPreviewReady(ready) {
    byId("placeholder").hidden = ready;
    canvas.hidden = !ready;
    byId("qr-display").classList.toggle("has-code", ready);
    save.disabled = menuSave.disabled = !ready;
}

function refreshPreview() {
    const length = utf8.encode(ssid.value).length;
    const invalidName = length > ssidLimit;
    const needsPassword = security.value !== "nopass";

    byId("ssid-count").textContent = `${length} / ${ssidLimit}`;
    ssid.setAttribute("aria-invalid", String(invalidName));
    byId("ssid-error").hidden = !invalidName;
    byId("password-field").hidden = !needsPassword;
    password.disabled = !needsPassword;
    byId("privacy-text").textContent = needsPassword
        ? "Den som har QR-koden kan läsa nätverkets lösenord."
        : "Den som har QR-koden kan se nätverkets namn.";

    if (invalidName) {
        showPlaceholder("Nätverksnamnet är för långt", "Förkorta det till högst 32 byte.", "Kontrollera nätverksnamnet");
        return;
    }

    if (!ssid.value || (needsPassword && !password.value)) {
        showPlaceholder(
            "Ingen QR-kod ännu",
            needsPassword ? "Ange nätverksnamn och lösenord." : "Ange nätverksnamnet.",
            "Väntar på nätverksuppgifter",
        );
        return;
    }

    try {
        const { QrCode } = qrcodegen;
        drawQr(QrCode.encodeText(wifiPayload(), QrCode.Ecc.MEDIUM));
        setPreviewReady(true);
        status.textContent = "QR-koden är klar att skanna";
    } catch (error) {
        const detail = error instanceof RangeError
            ? "Nätverksuppgifterna får inte plats i QR-koden."
            : "Kontrollera att alla programfiler finns på plats.";
        showPlaceholder("QR-koden kunde inte skapas", detail, "Kunde inte skapa QR-koden");
    }
}

function downloadPng() {
    if (save.disabled) return;

    const name = ssid.value.replace(/[<>:"/\\|?*\p{Cc}]/gu, "_").trim();
    try {
        const link = document.createElement("a");
        link.download = name ? `gaqrc-${name}.png` : "gaqrc-wifi.png";
        link.href = canvas.toDataURL("image/png");
        document.body.append(link);
        link.click();
        link.remove();
        status.textContent = "PNG-bilden är klar för hämtning";
    } catch {
        status.textContent = "PNG-bilden kunde inte sparas";
    }
}

function showPassword(visible) {
    password.type = visible ? "text" : "password";
    passwordToggle.textContent = visible ? "Dölj" : "Visa";
    passwordToggle.setAttribute("aria-label", visible ? "Dölj lösenordet" : "Visa lösenordet");
}

function clearFields() {
    form.reset();
    showPassword(false);
    refreshPreview();
}

function setMaximized(maximized) {
    appWindow.classList.toggle("maximized", maximized);
    const label = maximized ? "Återställ fönsterstorlek" : "Maximera";
    byId("maximize").title = label;
    byId("maximize").setAttribute("aria-label", label);
}

function hideWindow() {
    appWindow.hidden = true;
    byId("shortcut").focus();
}

function closeWindow() {
    clearFields();
    setMaximized(false);
    hideWindow();
}

form.addEventListener("submit", (event) => event.preventDefault());
form.addEventListener("input", refreshPreview);
passwordToggle.addEventListener("click", () => showPassword(password.type === "password"));
showPassword(false);
byId("shortcut").addEventListener("click", () => {
    appWindow.hidden = false;
    ssid.focus();
});
byId("minimize").addEventListener("click", hideWindow);
byId("maximize").addEventListener("click", () => setMaximized(!appWindow.classList.contains("maximized")));
byId("close").addEventListener("click", closeWindow);
byId("clear").addEventListener("click", () => {
    clearFields();
    ssid.focus();
});
save.addEventListener("click", downloadPng);

const menuToggles = Array.from(document.querySelectorAll(".menu-toggle"));

function setMenu(toggle, open) {
    toggle.setAttribute("aria-expanded", String(open));
    byId(toggle.getAttribute("aria-controls")).hidden = !open;
}

function closeMenus() {
    menuToggles.forEach((toggle) => setMenu(toggle, false));
}

menuToggles.forEach((toggle) => {
    toggle.addEventListener("click", () => {
        const wasOpen = toggle.getAttribute("aria-expanded") === "true";
        closeMenus();
        setMenu(toggle, !wasOpen);
    });
});

document.addEventListener("click", (event) => {
    if (!event.target.closest(".menu-item")) closeMenus();
});
document.addEventListener("focusin", (event) => {
    if (!event.target.closest(".menu-item")) closeMenus();
});
document.addEventListener("keydown", (event) => {
    if (event.key !== "Escape") return;
    const open = menuToggles.find((toggle) => toggle.getAttribute("aria-expanded") === "true");
    if (open) {
        closeMenus();
        open.focus();
    }
});

menuSave.addEventListener("click", () => {
    closeMenus();
    byId("file-toggle").focus();
    downloadPng();
});
byId("menu-clear").addEventListener("click", () => {
    clearFields();
    ssid.focus();
});
byId("menu-close").addEventListener("click", closeWindow);
byId("show-help").addEventListener("click", () => {
    closeMenus();
    byId("help-toggle").focus();
    byId("help-dialog").showModal();
});

function paintArtwork(surface) {
    const ctx = surface.getContext("2d");
    const navy = "#10175d";
    const teal = "#288381";
    const rect = (color, x, y, w, h) => {
        ctx.fillStyle = color;
        ctx.fillRect(x, y, w, h);
    };

    switch (surface.dataset.art) {
        case "app":
            rect(navy, 1, 1, 16, 16);
            rect("#fffdf1", 2, 2, 14, 14);
            for (const [x, y] of [[3, 3], [10, 3], [3, 10]]) {
                rect(navy, x, y, 5, 5);
                rect("#fffdf1", x + 1, y + 1, 3, 3);
                rect(teal, x + 2, y + 2, 1, 1);
            }
            rect(teal, 10, 10, 3, 2);
            rect(teal, 14, 11, 1, 4);
            rect(navy, 11, 13, 2, 2);
            rect(teal, 5, 17, 13, 1);
            rect(teal, 17, 5, 1, 13);
            break;
        case "preview":
            for (const [x, y] of [[0, 0], [20, 0], [0, 20]]) {
                rect("#759292", x, y, 9, 9);
                rect("#f9f8f2", x + 1, y + 1, 7, 7);
                rect("#759292", x + 3, y + 3, 3, 3);
            }
            for (const [x, y, w, h] of [
                [12, 0, 3, 3], [16, 4, 2, 5], [12, 8, 2, 5], [2, 12, 6, 2],
                [0, 15, 3, 3], [6, 16, 6, 2], [15, 12, 6, 2], [19, 14, 2, 4],
                [24, 11, 5, 3], [26, 17, 3, 6], [12, 20, 3, 6], [17, 20, 6, 2],
                [20, 23, 3, 6], [25, 26, 4, 3], [12, 27, 5, 2],
            ]) rect("#a6b8b2", x, y, w, h);
            break;
        case "save":
            rect(navy, 2, 1, 12, 14);
            rect("#b9d1c5", 4, 2, 7, 4);
            rect(navy, 8, 2, 2, 3);
            rect("#fffdf1", 4, 8, 8, 6);
            rect(teal, 5, 10, 6, 1);
            break;
        case "erase":
            rect(navy, 3, 4, 10, 10);
            rect(teal, 4, 5, 8, 8);
            rect("#fffdf1", 6, 6, 1, 6);
            rect("#fffdf1", 9, 6, 1, 6);
            rect(navy, 2, 3, 12, 1);
            rect(navy, 6, 1, 4, 2);
            break;
    }
}

document.querySelectorAll("canvas[data-art]").forEach(paintArtwork);
refreshPreview();
