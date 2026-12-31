// 提示条：出错和成功。没有内容时不要渲染。

export function MessageError({ text }: { text: string }) {
  return <div className="alert alert-danger" role="alert" data-testid="message-error">{text}</div>;
}

export function MessageSuccess({ text }: { text: string }) {
  return <div className="alert alert-success" role="status" data-testid="message-success">{text}</div>;
}
