"use strict";
Object.defineProperty(exports, "__esModule", { value: true });
const gui = require("@opencode/plugin/gui");
const { onCleanup } = require("solid-js");

const light = {
  palette: {
    neutral: "#faf9f5",
    ink: "#141413",
    primary: "#c6613f",
    accent: "#c6613f",
    success: "#4f7a3a",
    warning: "#96690f",
    error: "#b3372f",
    info: "#3a6ea5",
    interactive: "#b8552f",
    diffAdd: "#4f7a3a",
    diffDelete: "#b3372f",
  },
  overrides: {
    "text-weak": "#5e5d59",
    "syntax-comment": "#6f6d66",
    "syntax-keyword": "#a8452a",
    "syntax-string": "#4a7034",
    "syntax-primitive": "#2f6396",
    "syntax-variable": "#141413",
    "syntax-property": "#3d3d3a",
    "syntax-type": "#85590a",
    "syntax-constant": "#7a4a96",
    "syntax-operator": "#5e5d59",
    "syntax-punctuation": "#5e5d59",
    "syntax-object": "#141413",
  },
};

const dark = {
  palette: {
    neutral: "#262624",
    ink: "#f5f4ee",
    primary: "#d97757",
    accent: "#d97757",
    success: "#8fb573",
    warning: "#e0b060",
    error: "#e5776b",
    info: "#7fb0dd",
    interactive: "#e08b6d",
    diffAdd: "#8fb573",
    diffDelete: "#e5776b",
  },
  overrides: {
    "text-weak": "#b0aea5",
    "syntax-comment": "#9c9a92",
    "syntax-keyword": "#e8927c",
    "syntax-string": "#a3c585",
    "syntax-primitive": "#8fbce6",
    "syntax-variable": "#f5f4ee",
    "syntax-property": "#d8d6cc",
    "syntax-type": "#e5c07b",
    "syntax-constant": "#c9a0dc",
    "syntax-operator": "#b0aea5",
    "syntax-punctuation": "#b0aea5",
    "syntax-object": "#f5f4ee",
  },
};

// Every rule is scoped to this theme, so choosing another theme restores OpenCode's own look.
const css = `
[data-theme$=":claude-style"] {
  --cs-serif: Georgia, "Nirmala UI", "Times New Roman", serif;
  --cs-clay: #c6613f;
  --cs-clay-hover: #b05434;
  --cs-bubble: #f0eee6;
  --cs-code: #f5f3ec;
  --cs-line: #e3e0d5;
  --cs-card: #ffffff;
}
[data-theme$=":claude-style"][data-color-scheme="dark"] {
  --cs-clay: #c6613f;
  --cs-clay-hover: #d97757;
  --cs-bubble: #141413;
  --cs-code: #1d1d1b;
  --cs-line: #3d3d3a;
  --cs-card: #30302e;
}

/* Replies in a serif font; code keeps its own font */
[data-theme$=":claude-style"] [data-component="text-part"] [data-component="markdown"] {
  font-family: var(--cs-serif);
  font-size: calc(var(--font-size-base) * 1.1);
  line-height: 1.65;
}

[data-theme$=":claude-style"] [data-component="text-part"] [data-component="markdown"] :not(pre) > code {
  font-size: 0.86em;
}

/* The user's messages */
[data-theme$=":claude-style"] [data-component="user-message"] [data-slot="user-message-text"] {
  background: var(--cs-bubble);
  border-radius: 14px;
  padding: 10px 16px;
}

/* Message box */
[data-theme$=":claude-style"] [data-component="composer"] {
  background: var(--cs-card) !important;
  border-radius: 20px !important;
}

/* Send button, only when there is something to send */
[data-theme$=":claude-style"] [data-action="composer-submit"] {
  border-radius: 10px !important;
}
[data-theme$=":claude-style"] [data-action="composer-submit"]:not(:disabled, [aria-disabled="true"], [data-disabled]) {
  background: var(--cs-clay) !important;
  color: #ffffff !important;
}
[data-theme$=":claude-style"] [data-action="composer-submit"]:not(:disabled, [aria-disabled="true"], [data-disabled]):hover {
  background: var(--cs-clay-hover) !important;
}

/* Code blocks */
[data-theme$=":claude-style"] [data-component="markdown"] [data-component="markdown-code"] pre {
  background: var(--cs-code) !important;
  border: 1px solid var(--cs-line) !important;
  border-radius: 12px !important;
}

/* Greeting in place of the wordmark */
[data-theme$=":claude-style"] [data-component="new-session-wordmark"] {
  position: relative;
}
[data-theme$=":claude-style"] [data-component="new-session-wordmark"] > * {
  visibility: hidden !important;
}
[data-theme$=":claude-style"] [data-component="new-session-wordmark"]::before {
  content: var(--cs-greeting, "Hello");
  position: absolute;
  inset: 0;
  display: flex;
  align-items: flex-end;
  justify-content: center;
  padding-bottom: 16px;
  font-family: var(--cs-serif);
  font-size: 36px;
  line-height: 1.2;
  white-space: nowrap;
  color: var(--v2-text-text-base);
  pointer-events: none;
}
`;

function greeting(hour) {
  if (hour >= 5 && hour < 12) return "Good morning";
  if (hour >= 12 && hour < 17) return "Good afternoon";
  return "Good evening";
}

function showGreeting() {
  document.documentElement.style.setProperty("--cs-greeting", JSON.stringify(greeting(new Date().getHours())));
}

exports.default = gui.Plugin.define({
  setup(plugin) {
    showGreeting();
    // Checked every minute, so it also changes while OpenCode stays open.
    const timer = setInterval(showGreeting, 60000);
    onCleanup(() => clearInterval(timer));
    plugin.add(gui.Style, css);
    plugin.add(gui.Theme, { id: "claude-style", name: "Claude Style", light, dark });
  },
});
