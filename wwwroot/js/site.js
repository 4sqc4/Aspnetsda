/* ============================================================================
   КРОНА — клиентские улучшения.
   Принцип: сайт полностью работает без этого файла (формы и ссылки — обычные),
   а JavaScript добавляет быстрые действия, анимации и живую фильтрацию.
   ========================================================================== */

(() => {
    'use strict';

    const $ = (selector, root = document) => root.querySelector(selector);
    const $$ = (selector, root = document) => Array.from(root.querySelectorAll(selector));

    // ------------------------------------------------------------------ Тост
    const toastStack = $('[data-toast-stack]');

    function removeToast(toast) {
        if (!toast || toast.classList.contains('is-leaving')) return;
        toast.classList.add('is-leaving');
        window.setTimeout(() => toast.remove(), 320);
    }

    function showToast(message, type = 'success') {
        if (!toastStack) return;

        // Серверный тост и новые уведомления не должны накладываться друг на друга.
        $$('.toast', document).forEach(removeToast);

        const toast = document.createElement('div');
        toast.className = `toast toast--${type}`;
        toast.setAttribute('role', 'status');
        toast.innerHTML = `
            <span class="toast__dot"></span>
            <p></p>
            <button class="toast__close" type="button" aria-label="Закрыть уведомление">
                <svg class="icon" aria-hidden="true"><use href="#i-close"></use></svg>
            </button>`;
        toast.querySelector('p').textContent = message;
        toast.querySelector('[data-toast-close], .toast__close')
            .addEventListener('click', () => removeToast(toast));

        toastStack.appendChild(toast);
        window.setTimeout(() => removeToast(toast), 5200);
    }

    // Закрытие серверного тоста (он отрисован Razor после TempData).
    $$('[data-toast]').forEach((toast) => {
        const close = $('[data-toast-close]', toast);
        if (close) close.addEventListener('click', () => removeToast(toast));
        window.setTimeout(() => removeToast(toast), 6500);
    });

    // ------------------------------------------------------------- CSRF-токен
    function csrfToken() {
        const input = $('#csrf-token input[name="__RequestVerificationToken"]');
        return input ? input.value : '';
    }

    // --------------------------------------------------------------- Счётчик
    function updateCartCount(count) {
        $$('[data-cart-count]').forEach((node) => {
            node.textContent = String(count);
            node.classList.toggle('is-empty', count === 0);
            node.classList.remove('is-bumped');
            // Перезапуск CSS-анимации: без reflow класс не сработает повторно.
            void node.offsetWidth;
            node.classList.add('is-bumped');
        });
    }

    // ------------------------------------------------------- Добавление в корзину
    function bindAddToCart() {
        $$('form[data-add-form]').forEach((form) => {
            form.addEventListener('submit', async (event) => {
                // На странице корзины пусть работает обычный POST: после него
                // страница перерисуется и покажет актуальный состав.
                if (document.body.classList.contains('cart-page')) return;
                if (!window.fetch) return;

                event.preventDefault();

                const button = $('[data-add-button]', form);
                const label = button ? $('span', button) : null;
                const originalLabel = label ? label.textContent : '';
                const treeId = Number(form.querySelector('input[name="treeId"]')?.value);
                const quantity = 1;

                if (!treeId) return;

                if (button) {
                    button.disabled = true;
                    button.classList.add('is-loading');
                }

                try {
                    const response = await fetch('/api/cart/items', {
                        method: 'POST',
                        headers: {
                            'Content-Type': 'application/json',
                            'RequestVerificationToken': csrfToken()
                        },
                        body: JSON.stringify({ treeId, quantity })
                    });

                    const payload = await response.json().catch(() => null);

                    if (!response.ok) {
                        const message = payload?.detail || payload?.title || 'Не удалось добавить дерево.';
                        showToast(message, 'error');
                        return;
                    }

                    updateCartCount(payload.itemCount ?? 0);

                    if (label) {
                        label.textContent = 'Добавлено';
                        window.setTimeout(() => {
                            label.textContent = originalLabel;
                        }, 1600);
                    }

                    const name = $('.tree-card__title', form.closest('.tree-card'))?.textContent?.trim();
                    showToast(name ? `${name} — в корзине.` : 'Дерево добавлено в корзину.');
                } catch {
                    showToast('Сеть недоступна. Попробуйте ещё раз.', 'error');
                } finally {
                    if (button) {
                        button.disabled = false;
                        button.classList.remove('is-loading');
                    }
                }
            });
        });
    }

    // ------------------------------------------------------------ Шапка/скролл
    function bindHeader() {
        const header = $('[data-header]');
        if (!header) return;

        const onScroll = () => header.classList.toggle('is-scrolled', window.scrollY > 8);
        onScroll();
        window.addEventListener('scroll', onScroll, { passive: true });
    }

    // ----------------------------------------------------------- Мобильное меню
    function bindMobileMenu() {
        const menu = $('[data-mobile-menu]');
        const openButton = $('[data-menu-open]');
        const closeButton = $('[data-menu-close]');
        if (!menu || !openButton) return;

        const open = () => {
            menu.classList.add('is-open');
            menu.setAttribute('aria-hidden', 'false');
            openButton.setAttribute('aria-expanded', 'true');
            document.body.classList.add('menu-open');
            closeButton?.focus();
        };

        const close = () => {
            menu.classList.remove('is-open');
            menu.setAttribute('aria-hidden', 'true');
            openButton.setAttribute('aria-expanded', 'false');
            document.body.classList.remove('menu-open');
            openButton.focus();
        };

        openButton.addEventListener('click', open);
        closeButton?.addEventListener('click', close);

        $$('a', menu).forEach((link) => link.addEventListener('click', close));

        document.addEventListener('keydown', (event) => {
            if (event.key === 'Escape' && menu.classList.contains('is-open')) close();
        });
    }

    // ------------------------------------------------------- Живая фильтрация
    function bindCatalog() {
        const grid = $('[data-catalog-grid]');
        if (!grid) return;

        const cards = $$('[data-product-card]', grid);
        const originalOrder = new Map(cards.map((card, index) => [card, index]));
        const searchInput = $('[data-catalog-search], #catalog-search');
        const sortSelect = $('[data-catalog-sort]');
        const countNode = $('[data-result-count]');
        const wordNode = $('[data-result-word]');
        const emptyState = $('[data-catalog-empty]');

        const plural = (n) => {
            const mod10 = n % 10;
            const mod100 = n % 100;
            if (mod10 === 1 && mod100 !== 11) return 'дерево';
            if (mod10 >= 2 && mod10 <= 4 && (mod100 < 12 || mod100 > 14)) return 'дерева';
            return 'деревьев';
        };

        const applySearch = () => {
            const term = (searchInput?.value || '').trim().toLowerCase();
            let visible = 0;

            cards.forEach((card) => {
                const haystack = `${card.dataset.name || ''} ${card.textContent || ''}`.toLowerCase();
                const matches = !term || haystack.includes(term);
                card.hidden = !matches;
                if (matches) visible += 1;
            });

            if (countNode) countNode.textContent = String(visible);
            if (wordNode) wordNode.textContent = plural(visible);
            if (emptyState) emptyState.hidden = visible !== 0;
        };

        if (searchInput) {
            // debounce: не пересчитываем DOM на каждое нажатие мгновенно
            let timer;
            searchInput.addEventListener('input', () => {
                window.clearTimeout(timer);
                timer = window.setTimeout(applySearch, 120);
            });
        }

        if (sortSelect) {
            sortSelect.addEventListener('change', () => {
                const mode = sortSelect.value;
                const sorted = [...cards].sort((a, b) => {
                    if (mode === 'default') {
                        return (originalOrder.get(a) ?? 0) - (originalOrder.get(b) ?? 0);
                    }
                    if (mode === 'price-asc' || mode === 'price-desc') {
                        const diff = Number(a.dataset.price) - Number(b.dataset.price);
                        return mode === 'price-asc' ? diff : -diff;
                    }
                    if (mode === 'height-desc') {
                        return Number(b.dataset.height) - Number(a.dataset.height);
                    }
                    return 0;
                });

                sorted.forEach((card) => grid.appendChild(card));
            });
        }
    }

    // --------------------------------------------------------- Подтверждения
    function bindConfirmations() {
        $$('form[data-confirm]').forEach((form) => {
            form.addEventListener('submit', (event) => {
                if (!window.confirm(form.dataset.confirm)) event.preventDefault();
            });
        });
    }

    // ------------------------------------------------------------ Появление
    function bindReveal() {
        const elements = $$('[data-reveal]');
        if (!elements.length) return;

        if (!('IntersectionObserver' in window) ||
            window.matchMedia('(prefers-reduced-motion: reduce)').matches) {
            elements.forEach((element) => element.classList.add('is-visible'));
            return;
        }

        elements.forEach((element) => {
            const delay = Number(element.dataset.revealDelay || 0);
            element.style.transitionDelay = `${delay}ms`;
        });

        const observer = new IntersectionObserver((entries) => {
            entries.forEach((entry) => {
                if (!entry.isIntersecting) return;
                entry.target.classList.add('is-visible');
                observer.unobserve(entry.target);
            });
        }, { threshold: 0.12, rootMargin: '0px 0px -40px 0px' });

        elements.forEach((element) => observer.observe(element));
    }

    // --------------------------------------------------------------- Запуск
    bindHeader();
    bindMobileMenu();
    bindAddToCart();
    bindCatalog();
    bindConfirmations();
    bindReveal();
})();
