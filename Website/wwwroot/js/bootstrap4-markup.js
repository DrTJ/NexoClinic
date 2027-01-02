// The pages use the attributes of Bootstrap 4 (data-toggle), but the site runs Bootstrap 5, which only
// reads data-bs-toggle. Without this, no menu, tab or dialog opens.
(function () {
    const names = ['toggle', 'dismiss', 'target', 'parent', 'placement'];
    function translate(root) {
        for (const name of names) {
            for (const element of root.querySelectorAll('[data-' + name + ']')) {
                if (!element.hasAttribute('data-bs-' + name)) {
                    element.setAttribute('data-bs-' + name, element.getAttribute('data-' + name));
                }
            }
        }
    }
    translate(document);
    // Some pages add parts later, such as search results.
    new MutationObserver(changes => changes.forEach(change => change.addedNodes.forEach(node => {
        if (node.nodeType === Node.ELEMENT_NODE) {
            translate(node.parentElement || node);
        }
    }))).observe(document.body, { childList: true, subtree: true });
})();
