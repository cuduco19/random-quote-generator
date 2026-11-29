const quoteText = document.getElementById('quote-text');
const quoteAuthor = document.getElementById('quote-author');
const quoteCategory = document.getElementById('quote-category');
const favoriteBtn = document.getElementById('favorite-quote');
const historyList = document.getElementById('history-list');

export function renderQuote(quote) {
    quoteText.textContent = quote.content;
    quoteAuthor.textContent = `— ${quote.author}`;

    if (quoteCategory) {
        if (quote.category) {
            quoteCategory.textContent = quote.category;
            quoteCategory.hidden = false;
        } else {
            quoteCategory.hidden = true;
        }
    }

    if (favoriteBtn) {
        if (quote.id) {
            favoriteBtn.hidden = false;
            favoriteBtn.dataset.quoteId = quote.id;
            favoriteBtn.textContent = quote.isFavorite ? '★' : '☆';
            favoriteBtn.classList.toggle('favorited', Boolean(quote.isFavorite));
            favoriteBtn.setAttribute('aria-pressed', String(Boolean(quote.isFavorite)));
        } else {
            favoriteBtn.hidden = true;
            delete favoriteBtn.dataset.quoteId;
        }
    }
}

export function renderHistory(quoteHistory) {
    historyList.innerHTML = '';

    if (quoteHistory.length === 0) {
        historyList.innerHTML = '<li class="history-empty">No quotes in history yet.</li>';
        return;
    }

    quoteHistory.forEach((item) => {
        const li = document.createElement('li');
        li.innerHTML = `
            <div class="history-quote">"${item.content}"</div>
            <div class="history-author">— ${item.author}</div>
        `;

        li.addEventListener('click', () => renderQuote(item));

        li.setAttribute('tabindex', '0');
        li.addEventListener('keydown', (e) => {
            if (e.key === 'Enter' || e.key === ' ') {
                e.preventDefault();
                renderQuote(item);
            }
        });

        historyList.appendChild(li);
    });
}