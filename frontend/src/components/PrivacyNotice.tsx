import { useEffect, useRef, useState } from 'react';
import { ShieldCheck, X } from 'lucide-react';
import './privacy.css';

export function PrivacyNotice() {
  const dialog = useRef<HTMLDialogElement>(null);
  const [unread, setUnread] = useState(() => {
    try { return localStorage.getItem('portal-privacy-notice-v1') !== 'read'; }
    catch { return true; }
  });
  useEffect(() => { if (unread && !dialog.current?.open) dialog.current?.showModal(); }, [unread]);
  function acknowledge() {
    try { localStorage.setItem('portal-privacy-notice-v1', 'read'); } catch { /* Storage may be disabled. */ }
    setUnread(false);
    dialog.current?.close();
  }
  return <>
    <button className="privacy-trigger" onClick={() => dialog.current?.showModal()}><ShieldCheck size={18} />Защита персональных данных</button>
    <dialog ref={dialog} className="privacy-dialog" aria-labelledby="privacy-heading">
      <button className="privacy-close" aria-label="Закрыть уведомление" onClick={() => dialog.current?.close()}><X size={20} /></button>
      <span className="privacy-emblem"><ShieldCheck size={28} /></span>
      <h2 id="privacy-heading">Ваши данные и безопасность</h2>
      <p>{__PAGES_DEMO__ ? 'Вы находитесь в демонстрационной версии. Все имена, сделки и суммы вымышлены. Формы регистрации и отправки персональных данных здесь отсутствуют.' : 'Портал предназначен для работы с данными партнёрской программы. Передавайте только сведения, необходимые для сотрудничества, и только при наличии основания для их обработки.'}</p>
      <ul>
        <li>Не передавайте пароли, коды доступа, паспортные данные и банковские реквизиты через общедоступные материалы.</li>
        <li>В основном приложении доступ к данным зависит от роли пользователя и его организации. Не передавайте свою учётную запись другим людям.</li>
        <li>По вопросам доступа, исправления или удаления персональных данных обращайтесь к администратору организации, предоставившей вам доступ.</li>
      </ul>
      <p className="privacy-detail">Для отметки о прочтении этот браузер сохраняет только значение «уведомление прочитано» в localStorage. Его можно удалить в настройках сайта. Хостинг может обрабатывать технические сведения о запросах согласно своей политике конфиденциальности.</p>
      <p className="privacy-detail">Это информационное уведомление. Кнопка ниже подтверждает ознакомление и не является согласием на обработку персональных данных.</p>
      <button className="privacy-acknowledge" onClick={acknowledge}>Понятно</button>
    </dialog>
  </>;
}
