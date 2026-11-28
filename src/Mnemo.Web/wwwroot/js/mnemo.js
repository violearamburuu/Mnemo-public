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

  // Remembers the last subject so every page starts on it.
  getLastSubject() {
    return localStorage.getItem("mnemo.subject");
  },

  setLastSubject(subjectId) {
    localStorage.setItem("mnemo.subject", String(subjectId));
  },
};
