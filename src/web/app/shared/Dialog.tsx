// 弹窗：遮住页面的一个框。里面的按钮（submit、cancel）由调用的人放。关闭就是把它从页面上拿掉。
import type { ReactNode } from 'react';

interface Props {
  title: string;
  children: ReactNode;
}

export function Dialog({ title, children }: Props) {
  return (
    <>
      <div className="modal d-block" role="dialog" aria-modal="true" aria-labelledby="dialog-title" data-testid="dialog" tabIndex={-1}>
        <div className="modal-dialog">
          <div className="modal-content">
            <div className="modal-header">
              <h5 className="modal-title" id="dialog-title">{title}</h5>
            </div>
            <div className="modal-body">{children}</div>
          </div>
        </div>
      </div>
      <div className="modal-backdrop show" />
    </>
  );
}
