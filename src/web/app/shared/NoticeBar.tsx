// 表单整体的提示：出错或成功，没有时不渲染。
import { MessageError, MessageSuccess } from './Message';
import type { Notice } from './useForm';

export function NoticeBar({ notice }: { notice: Notice | null }) {
  if (notice === null) {
    return null;
  }
  return notice.kind === 'error' ? <MessageError text={notice.text} /> : <MessageSuccess text={notice.text} />;
}
