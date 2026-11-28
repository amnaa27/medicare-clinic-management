// dark mode - remember the choice in the browser
if (localStorage.getItem("theme") === "dark") {
    document.body.classList.add("dark");
}

// accessibility settings (saved in the browser)
function applyAccessibility() {
    var html = document.documentElement;
    html.classList.remove("text-small", "text-large");
    var size = localStorage.getItem("textSize");
    if (size === "small") html.classList.add("text-small");
    if (size === "large") html.classList.add("text-large");

    document.body.classList.toggle("high-contrast", localStorage.getItem("highContrast") === "1");
    document.body.classList.toggle("reduced-motion", localStorage.getItem("reducedMotion") === "1");
}
applyAccessibility();

function setTextSize(size) {
    localStorage.setItem("textSize", size);
    applyAccessibility();
}

function toggleSetting(name) {
    var now = localStorage.getItem(name) === "1" ? "0" : "1";
    localStorage.setItem(name, now);
    applyAccessibility();
}

function toggleTheme() {
    document.body.classList.toggle("dark");
    var isDark = document.body.classList.contains("dark");
    localStorage.setItem("theme", isDark ? "dark" : "light");
}

// live notifications with SignalR (only runs if the user is logged in)
function startNotifications() {
    var connection = new signalR.HubConnectionBuilder().withUrl("/notificationHub").withAutomaticReconnect().build();

    connection.on("ReceiveNotification", function (title, message, kind) {
        var box = document.getElementById("toastBox");
        var div = document.createElement("div");
        div.className = "alert shadow";
        div.setAttribute("role", "alert");

        var strong = document.createElement("strong");
        strong.innerText = title;
        var text = document.createElement("div");
        text.innerText = message;
        div.appendChild(strong);
        div.appendChild(text);

        box.appendChild(div);
        setTimeout(function () { div.remove(); }, 9000);

        // pages can react to a live notification (the doctor dashboard reloads for new bookings)
        if (typeof onLiveNotification === "function") onLiveNotification(kind);
    });

    connection.start().catch(function (err) { console.log(err.toString()); });
}
