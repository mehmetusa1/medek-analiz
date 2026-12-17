// Synchronize aria-invalid and aria-describedby with CSS :user-invalid
// and announce newly revealed errors through one polite live region.
export function initAriaInvalidSync(): () => void {
  const linkError = (el: HTMLElement, shown: boolean) => {
    const errorId = el.dataset.error;
    if (!errorId) return;
    const ids = (el.getAttribute('aria-describedby') || '')
      .split(/\s+/)
      .filter((id) => id && id !== errorId);
    if (shown) ids.push(errorId);
    if (ids.length) el.setAttribute('aria-describedby', ids.join(' '));
    else el.removeAttribute('aria-describedby');
  };

  const announcer = document.createElement('div');
  announcer.setAttribute('aria-live', 'polite');
  announcer.classList.add('visually-hidden');
  document.body.append(announcer);

  let announceTimer: number | undefined;
  let announcedField: HTMLElement | null = null;

  const flagged = new WeakSet<Element>();
  const announced = new WeakSet<Element>();

  const syncAria = (target: EventTarget | null, shouldAnnounce = false) => {
    if (!(target instanceof HTMLElement)) return;
    if (!target.matches('input, select, textarea')) return;

    let invalid = false;
    try {
      invalid = target.matches(':user-invalid');
    } catch {
      invalid = target.classList.contains('user-invalid-fallback');
    }

    if (invalid) {
      if (shouldAnnounce && !announced.has(target)) {
        const errorEl = target.dataset.error ? document.getElementById(target.dataset.error) : null;
        if (errorEl) {
          window.clearTimeout(announceTimer);
          announcer.textContent = '';
          announcedField = target;
          announceTimer = window.setTimeout(() => {
            announcer.textContent = (errorEl.textContent || '').replace(/\s+/g, ' ').trim();
          }, 500);
          announced.add(target);
        }
      }
      target.setAttribute('aria-invalid', 'true');
      linkError(target, true);
      flagged.add(target);
    } else if (flagged.has(target) || target.getAttribute('aria-invalid') !== 'true') {
      target.setAttribute('aria-invalid', 'false');
      linkError(target, false);
      flagged.delete(target);
      announced.delete(target);
      if (announcedField === target) {
        window.clearTimeout(announceTimer);
        announcer.textContent = '';
      }
    }
  };

  const onBlur = (e: FocusEvent) => syncAria(e.target, true);
  const onInput = (e: Event) => {
    if (e.target instanceof HTMLElement && e.target.hasAttribute('aria-invalid')) {
      syncAria(e.target);
    }
  };
  const onChange = (e: Event) => syncAria(e.target, true);
  const onInvalid = (e: Event) => {
    if (e.target instanceof Element) announced.add(e.target);
    syncAria(e.target);
  };

  document.addEventListener('blur', onBlur, true);
  document.addEventListener('input', onInput);
  document.addEventListener('change', onChange, true);
  document.addEventListener('invalid', onInvalid, true);

  return () => {
    document.removeEventListener('blur', onBlur, true);
    document.removeEventListener('input', onInput);
    document.removeEventListener('change', onChange, true);
    document.removeEventListener('invalid', onInvalid, true);
    window.clearTimeout(announceTimer);
    announcer.remove();
  };
}
