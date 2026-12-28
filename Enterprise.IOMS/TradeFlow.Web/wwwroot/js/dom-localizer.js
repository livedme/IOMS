(() => {
  'use strict';

  const dict = window.IOMS_I18N;
  if (!dict || typeof dict !== 'object') {
    return;
  }

  const skipTags = new Set(['SCRIPT', 'STYLE', 'NOSCRIPT', 'CODE', 'PRE', 'TEXTAREA']);
  const attrNames = ['title', 'placeholder', 'aria-label', 'alt'];
  const pending = new Set();
  let scheduled = false;

  const normalize = (value) => (value || '').replace(/\s+/g, ' ').trim();

  function shouldSkip(element) {
    if (!element) return true;
    if (skipTags.has(element.nodeName)) return true;
    return Boolean(element.closest && element.closest('[data-no-translate], .no-translate, .notranslate'));
  }

  function translateTextValue(value) {
    const key = normalize(value);
    if (!key) return null;

    const translated = dict[key];
    if (typeof translated !== 'string' || !translated || translated === key) {
      return null;
    }

    const leading = (value.match(/^\s*/) || [''])[0];
    const trailing = (value.match(/\s*$/) || [''])[0];
    return leading + translated + trailing;
  }

  function translateTextNode(node) {
    if (!node || node.nodeType !== Node.TEXT_NODE) return;

    const parent = node.parentElement;
    if (!parent || shouldSkip(parent)) return;

    const current = node.nodeValue;
    if (!current) return;

    const next = translateTextValue(current);
    if (next !== null && next !== current) {
      node.nodeValue = next;
    }
  }

  function translateAttributes(element) {
    if (!element || element.nodeType !== Node.ELEMENT_NODE || shouldSkip(element)) return;

    for (const name of attrNames) {
      if (!element.hasAttribute(name)) continue;

      const value = element.getAttribute(name);
      const key = normalize(value);
      const translated = dict[key];
      if (typeof translated === 'string' && translated && translated !== key) {
        element.setAttribute(name, translated);
      }
    }
  }

  function translateElement(element) {
    if (!element || element.nodeType !== Node.ELEMENT_NODE || shouldSkip(element)) return;

    translateAttributes(element);

    const walker = document.createTreeWalker(element, NodeFilter.SHOW_TEXT, null);
    let node = walker.nextNode();
    while (node) {
      translateTextNode(node);
      node = walker.nextNode();
    }

    if (element.querySelectorAll) {
      for (const child of element.querySelectorAll('*')) {
        translateAttributes(child);
      }
    }
  }

  function translateTitle() {
    const current = document.title;
    const next = translateTextValue(current);
    if (next !== null && next !== current) {
      document.title = next.trim();
    }
  }

  function translateRoot(root) {
    if (!root) return;

    if (root.nodeType === Node.TEXT_NODE) {
      translateTextNode(root);
      return;
    }

    if (root.nodeType === Node.ELEMENT_NODE) {
      translateElement(root);
    }
  }

  function flush() {
    scheduled = false;

    for (const node of pending) {
      if (node.nodeType === Node.TEXT_NODE) {
        translateTextNode(node);
      } else if (node.nodeType === Node.ELEMENT_NODE) {
        translateRoot(node);
      }
    }

    pending.clear();
    translateTitle();
  }

  function schedule(node) {
    if (!node) return;
    pending.add(node);

    if (!scheduled) {
      scheduled = true;
      requestAnimationFrame(flush);
    }
  }

  function init() {
    if (!document.body) return;

    translateRoot(document.body);
    translateTitle();

    const observer = new MutationObserver((mutations) => {
      for (const mutation of mutations) {
        if (mutation.type === 'characterData') {
          schedule(mutation.target);
        } else if (mutation.type === 'attributes') {
          schedule(mutation.target);
        } else {
          for (const node of mutation.addedNodes) {
            schedule(node);
          }
        }
      }
    });

    observer.observe(document.body, {
      childList: true,
      subtree: true,
      characterData: true,
      attributes: true,
      attributeFilter: attrNames
    });
  }

  if (document.readyState === 'loading') {
    document.addEventListener('DOMContentLoaded', init, { once: true });
  } else {
    init();
  }
})();
