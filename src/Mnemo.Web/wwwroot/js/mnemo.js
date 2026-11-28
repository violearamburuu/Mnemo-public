// Small browser helpers for Mnemo.
(() => {
  // Markdig leaves math as <span class="math">\(...\)</span> and <div class="math">\[...\]</div>.
  // Draw each one with KaTeX once. This runs on its own (no Blazor call needed), so math shows up in the
  // server-rendered page right away and in anything Blazor adds later.
  function renderMath(root) {
    if (typeof katex === "undefined") {
      return;
    }

    root.querySelectorAll(".math:not([data-katex])").forEach((element) => {
      const source = element.textContent.trim();
      const display = element.tagName === "DIV" || source.startsWith("\\[");
      const tex = source.replace(/^\\[([]/, "").replace(/\\[)\]]$/, "");
      try {
        katex.render(tex, element, { displayMode: display, throwOnError: false });
      } catch {
        // Leave the source text visible if KaTeX can't parse it.
      }
      element.dataset.katex = "1";
    });
  }

  // Mermaid is big (~3.5 MB), so it is only downloaded when a page has a ```mermaid block.
  const mermaidSource = document.currentScript?.dataset.mermaidSrc;
  let mermaidLoading = null;
  let diagramCount = 0;

  function loadMermaid() {
    if (!mermaidLoading) {
      mermaidLoading = new Promise((resolve, reject) => {
        const script = document.createElement("script");
        script.src = mermaidSource;
        script.onload = () => {
          mermaid.initialize({
            startOnLoad: false,
            securityLevel: "strict",
            theme: "base",
            themeVariables: {
              fontFamily: "'Plus Jakarta Sans', system-ui, sans-serif",
              primaryColor: "#fdeef4",
              primaryBorderColor: "#d6457e",
              primaryTextColor: "#2a1e24",
              secondaryColor: "#fff7f9",
              tertiaryColor: "#ffffff",
              lineColor: "#7a6670",
            },
          });
          resolve(window.mermaid);
        };
        script.onerror = reject;
        document.head.append(script);
      });
    }

    return mermaidLoading;
  }

  // Markdig writes ```mermaid as <pre><code class="language-mermaid">. The <pre> stays in place (Blazor owns it)
  // and only its content is swapped for the drawing; if the diagram doesn't parse, the code stays visible.
  async function renderDiagrams(root) {
    const blocks = [...root.querySelectorAll("pre:not([data-mermaid]) > code.language-mermaid")];
    if (blocks.length === 0 || !mermaidSource) {
      return;
    }

    blocks.forEach((code) => (code.parentElement.dataset.mermaid = "pending"));
    let library;
    try {
      library = await loadMermaid();
    } catch {
      blocks.forEach((code) => (code.parentElement.dataset.mermaid = "error"));
      return;
    }

    for (const code of blocks) {
      const pre = code.parentElement;
      const source = code.textContent;
      try {
        if (!(await library.parse(source, { suppressErrors: true }))) {
          pre.dataset.mermaid = "error";
          continue;
        }

        const { svg } = await library.render(`mnemo-diagram-${++diagramCount}`, source);
        pre.innerHTML = svg;
        pre.classList.add("diagram");
        pre.dataset.mermaid = "done";
      } catch {
        pre.dataset.mermaid = "error";
      }
    }
  }

  let scheduled = false;
  function scheduleRender() {
    if (scheduled) {
      return;
    }

    scheduled = true;
    requestAnimationFrame(() => {
      scheduled = false;
      renderMath(document.body);
      renderDiagrams(document.body);
    });
  }

  // Light/dark mode. App.razor sets data-theme on <html> before the page is drawn; this keeps the browser
  // bar color in step and handles the header button. The choice is saved per browser.
  const themeColors = { light: "#FFF7F9", dark: "#342830" };

  function applyTheme(theme) {
    document.documentElement.dataset.theme = theme;
    document.querySelector('meta[name="theme-color"]')?.setAttribute("content", themeColors[theme]);
  }

  applyTheme(document.documentElement.dataset.theme === "dark" ? "dark" : "light");

  document.addEventListener("click", (event) => {
    if (!event.target.closest("[data-theme-toggle]")) {
      return;
    }

    const next = document.documentElement.dataset.theme === "dark" ? "light" : "dark";
    localStorage.setItem("mnemo.theme", next);
    applyTheme(next);
  });

  document.addEventListener("DOMContentLoaded", () => {
    renderMath(document.body);
    renderDiagrams(document.body);
    new MutationObserver(scheduleRender).observe(document.body, { childList: true, subtree: true });
  });

  window.mnemo = {
    // Scrolls to the element named in the URL fragment (a cited chunk) and highlights it.
    scrollToHash() {
      const id = decodeURIComponent(location.hash.slice(1));
      const target = id && document.getElementById(id);
      if (!target) {
        return;
      }

      document.querySelectorAll(".highlight").forEach((element) => element.classList.remove("highlight"));
      target.classList.add("highlight");
      target.scrollIntoView({ behavior: "smooth", block: "start" });
    },

    // Remembers the last subject so every page starts on it.
    getLastSubject() {
      return localStorage.getItem("mnemo.subject");
    },

    setLastSubject(subjectId) {
      localStorage.setItem("mnemo.subject", String(subjectId));
    },
  };
})();
