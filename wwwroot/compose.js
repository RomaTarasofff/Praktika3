const channels = document.querySelectorAll('input[name="Channel"]');
const recipient = document.getElementById("Recipient");
const subject = document.getElementById("Subject");
const subjectField = document.getElementById("subject-field");
const recipientHelp = document.getElementById("recipient-help");
const attachment = document.getElementById("Attachment");
const attachmentHelp = document.getElementById("attachment-help");

function updateChannel() {
    const isEmail = document.getElementById("channel-email").checked;
    subjectField.hidden = !isEmail;
    subject.disabled = !isEmail;
    subject.required = isEmail;
    recipient.type = isEmail ? "email" : "text";
    recipient.placeholder = isEmail ? "name@example.com" : "123456789 или @channel";
    recipientHelp.textContent = isEmail
        ? "Один адрес электронной почты."
        : "В личном чате укажите числовой chat_id. Сначала получатель должен начать диалог с ботом.";
    attachmentHelp.textContent = isEmail
        ? "Один файл размером до 10 МиБ."
        : "Один файл до 10 МиБ. С вложением текст сообщения ограничен 1024 символами.";
}

for (const channel of channels) {
    channel.addEventListener("change", updateChannel);
}
updateChannel();
