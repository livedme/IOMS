(function () {
    const MIN_HEIGHT = 240;
    const BOTTOM_GAP = 24;
    let frame = null;

    function updateTableHeights() {
        frame = null;
        const containers = document.querySelectorAll('.mud-main-content .mud-table-container');
        if (!containers.length) return;

        containers.forEach(function (container) {
            if (container.closest('.mud-dialog')) return;

            const main = container.closest('.mud-main-content');
            if (!main) return;

            const rect = container.getBoundingClientRect();
            if (rect.width === 0 && rect.height === 0) return;

            const tableRoot = container.closest('.mud-table');
            let extraBelow = 0;
            if (tableRoot) {
                const rootRect = tableRoot.getBoundingClientRect();
                extraBelow = Math.max(0, rootRect.bottom - rect.bottom);
            }

            const mainRect = main.getBoundingClientRect();
            const top = rect.top - mainRect.top + main.scrollTop;
            const available = Math.floor(main.clientHeight - top - BOTTOM_GAP - extraBelow);
            const height = Math.max(MIN_HEIGHT, available);
            const heightValue = height + 'px';

            container.dataset.dynamicHeight = 'true';
            if (container.style.maxHeight !== 'none') container.style.maxHeight = 'none';
            if (container.style.height !== heightValue) container.style.height = heightValue;
        });
    }

    function schedule() {
        if (frame !== null) return;
        frame = window.requestAnimationFrame(updateTableHeights);
    }

    window.addEventListener('resize', schedule, { passive: true });
    window.addEventListener('load', schedule);
    window.addEventListener('orientationchange', schedule);
    document.addEventListener('DOMContentLoaded', schedule);

    if (window.MutationObserver) {
        new MutationObserver(schedule).observe(document.documentElement, {
            childList: true,
            subtree: true,
            attributes: true,
            attributeFilter: ['class', 'hidden', 'style']
        });
    }

    if (window.ResizeObserver) {
        const observer = new ResizeObserver(schedule);
        const observeMain = function () {
            const main = document.querySelector('.mud-main-content');
            if (main) observer.observe(main);
        };
        observeMain();
        document.addEventListener('DOMContentLoaded', observeMain);
    }

    if (document.readyState === 'loading') {
        document.addEventListener('DOMContentLoaded', schedule);
    } else {
        schedule();
    }
})();
