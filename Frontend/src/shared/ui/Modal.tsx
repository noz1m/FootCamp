import { useEffect, useRef, type ReactNode } from 'react';
import { X } from 'lucide-react';
import { cn } from '../lib/cn';

interface ModalProps {
  open: boolean;
  onClose: () => void;
  title: ReactNode;
  children: ReactNode;
  footer?: ReactNode;
  size?: 'sm' | 'md' | 'lg';
}

const widths = { sm: 'max-w-md', md: 'max-w-lg', lg: 'max-w-3xl' };

// Нативный <dialog>: фокус удерживается внутри окна, Esc закрывает, фон недоступен для скринридера
export function Modal({ open, onClose, title, children, footer, size = 'md' }: ModalProps) {
  const ref = useRef<HTMLDialogElement>(null);

  useEffect(() => {
    const dialog = ref.current;
    if (!dialog) return;
    if (open && !dialog.open) dialog.showModal();
    if (!open && dialog.open) dialog.close();
  }, [open]);

  return (
    <dialog
      ref={ref}
      onClose={onClose}
      onClick={(e) => {
        if (e.target === ref.current) onClose(); // клик по подложке
      }}
      aria-labelledby="modal-title"
      className={cn('m-auto w-[calc(100%-2rem)] rounded-2xl bg-white p-0 shadow-pop animate-slide-up', widths[size])}
    >
      {open && (
        <div className="flex max-h-[85vh] flex-col">
          <div className="flex items-center justify-between gap-4 border-b border-ink-100 px-5 py-4">
            <h2 id="modal-title" className="text-lg font-semibold text-ink-900">
              {title}
            </h2>
            <button type="button" onClick={onClose} className="rounded-lg p-1 text-ink-500 hover:bg-ink-100" aria-label="Закрыть">
              <X className="size-5" />
            </button>
          </div>
          <div className="overflow-y-auto px-5 py-4">{children}</div>
          {footer && <div className="flex justify-end gap-2 border-t border-ink-100 px-5 py-3">{footer}</div>}
        </div>
      )}
    </dialog>
  );
}
