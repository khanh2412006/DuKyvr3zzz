/* ═══════════════════════════════════════════════════════════════════
   Du ký – site.js  (ASP.NET Core MVC version)
   Replaces localStorage logic with server-side session.
   Handles UI interactions: sidebar, alerts, confirmations.
   ═══════════════════════════════════════════════════════════════════ */

document.addEventListener('DOMContentLoaded', () => {

    // ── Sidebar (mobile) ─────────────────────────────────────────────
    const sidebar   = document.getElementById('sidebar');
    const overlay   = document.getElementById('sidebar-overlay');
    const menuBtn   = document.getElementById('menu-toggle');
    const closeBtn  = document.getElementById('close-sidebar');

    function openSidebar() {
        sidebar?.classList.add('open');
        sidebar?.classList.remove('-translate-x-full');
        overlay?.classList.remove('hidden');
        document.body.style.overflow = 'hidden';
    }

    function closeSidebar() {
        sidebar?.classList.remove('open');
        sidebar?.classList.add('-translate-x-full');
        overlay?.classList.add('hidden');
        document.body.style.overflow = '';
    }

    menuBtn?.addEventListener('click', openSidebar);
    closeBtn?.addEventListener('click', closeSidebar);
    overlay?.addEventListener('click', closeSidebar);

    // Close on ESC
    document.addEventListener('keydown', e => {
        if (e.key === 'Escape') closeSidebar();
    });

    // ── Auto-dismiss success alert after 4s ──────────────────────────
    const successAlert = document.getElementById('alert-success');
    if (successAlert) {
        setTimeout(() => {
            successAlert.style.transition = 'opacity 0.4s ease';
            successAlert.style.opacity    = '0';
            setTimeout(() => successAlert.remove(), 400);
        }, 4000);
    }

    // ── Search input — submit on Enter, clear button ─────────────────
    const searchInput = document.getElementById('search-input');
    if (searchInput) {
        // Highlight if has value
        if (searchInput.value.trim()) {
            searchInput.classList.add('ring-1', 'ring-accent', 'border-accent');
        }
        // Clear on Escape
        searchInput.addEventListener('keydown', e => {
            if (e.key === 'Escape') {
                searchInput.value = '';
                searchInput.form?.submit();
            }
        });
    }

    // ── Confirm-delete forms (extra safety net beyond inline onsubmit) ─
    document.querySelectorAll('form[data-confirm]').forEach(form => {
        form.addEventListener('submit', e => {
            const msg = form.dataset.confirm || 'Bạn có chắc chắn không?';
            if (!confirm(msg)) e.preventDefault();
        });
    });

    // ── Add-to-cart button — show brief loading state ─────────────────
    document.querySelectorAll('form[data-cart]').forEach(form => {
        form.addEventListener('submit', () => {
            const btn = form.querySelector('button[type="submit"]');
            if (btn) {
                btn.disabled = true;
                btn.innerHTML = '<span class="spinner"></span>';
            }
        });
    });

    // ── Order status select — highlight changed rows ──────────────────
    document.querySelectorAll('select[name="status"]').forEach(sel => {
        const original = sel.value;
        sel.addEventListener('change', () => {
            const row = sel.closest('div');
            if (sel.value !== original) {
                sel.classList.add('border-accent', 'ring-1', 'ring-accent');
            } else {
                sel.classList.remove('border-accent', 'ring-1', 'ring-accent');
            }
        });
    });

    // ── Product image preview (admin form) ───────────────────────────
    const imageInput   = document.querySelector('input[name="Image"]');
    const imagePreview = document.getElementById('image-preview');
    if (imageInput && imagePreview) {
        imageInput.addEventListener('input', () => {
            const url = imageInput.value.trim();
            imagePreview.src = url || '/images/placeholder.png';
            imagePreview.onerror = () => { imagePreview.src = '/images/placeholder.png'; };
        });
        // Init
        if (imageInput.value) imagePreview.src = imageInput.value;
    }

    // ── Salary formatter (admin staff form) ──────────────────────────
    const salaryInput = document.querySelector('input[name="Salary"]');
    if (salaryInput) {
        salaryInput.addEventListener('blur', () => {
            const val = parseInt(salaryInput.value.replace(/\D/g, ''), 10);
            if (!isNaN(val)) salaryInput.value = val;
        });
    }

    // ── Smooth scroll to first validation error ───────────────────────
    const firstError = document.querySelector('[data-valmsg-for]');
    if (firstError && firstError.textContent.trim()) {
        firstError.scrollIntoView({ behavior: 'smooth', block: 'center' });
    }

    // ── Table row click → navigate (admin tables with data-href) ─────
    document.querySelectorAll('tr[data-href]').forEach(row => {
        row.style.cursor = 'pointer';
        row.addEventListener('click', e => {
            if (!e.target.closest('button, a, form, input, select')) {
                window.location.href = row.dataset.href;
            }
        });
    });

});
