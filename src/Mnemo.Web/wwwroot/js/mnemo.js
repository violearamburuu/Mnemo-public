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

  let scheduled = false;
  function scheduleRender() {
    if (scheduled) {
      return;
    }

    scheduled = true;
    requestAnimationFrame(() => {
      scheduled = false;
      renderMath(document.body);
    });
  }

  document.addEventListener("DOMContentLoaded", () => {
    renderMath(document.body);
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
