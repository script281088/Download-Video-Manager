# Download Video Manager v1.3

### Русский

- **Обновление yt-dlp.** При отказе GitHub API доступен резервный путь через GitHub Releases. Для сетевых сбоев добавлен запуск штатного обновления на временной копии. Перед активацией проверяется SHA-256.
- **Ошибки HTTP.** Программа различает запрет доступа и лимит запросов. При наличии данных сервера показывается местное время повтора.
- **Кеш.** Ответы GitHub API сохраняются в памяти на 10 минут отдельно для каждого канала.
- **Журнал.** В настройках появилась кнопка «Журнал» для просмотра updates.log.

### English

- **yt-dlp updates.** GitHub Releases provides a fallback when the API fails. Network errors can trigger the native updater on a temporary copy. SHA-256 is checked before activation.
- **HTTP errors.** Access denials and rate limits are reported separately. Retry times appear in local time when provided by the server.
- **Cache.** GitHub API results are cached in memory per channel for 10 minutes.
- **Update log.** Settings now includes a «Журнал» button that opens updates.log.

<details>
<summary>SHA-256 · DownloadVideo-Setup-x64.exe</summary>

4D9012FB135572EAC4F4868683749ACAFD9F75CB0C9D75F83E64C086C4C9F680

[MIT](LICENSE) · [Компоненты](THIRD_PARTY_NOTICES.md) · [Исходники](SOURCE_CODE.md)
</details>
