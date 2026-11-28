// Small browser helpers called from Blazor through JS interop.
window.mnemo = {
  // Draws the math that Markdig left in .math elements (\( \) inline, \[ \] display) with KaTeX.
  renderMath(element) {
    if (!element || typeof renderMathInElement !== "function") {
      return;
    }

    renderMathInElement(element, {
      delimiters: [
        { left: "\\[", right: "\\]", display: true },
        { left: "\\(", right: "\\)", display: false },
      ],
      throwOnError: false,
    });
  },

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
