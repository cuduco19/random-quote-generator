import { fetchQuote, createQuote, toggleFavoriteQuote, FALLBACK } from './api.js';
import { getHistory, addQuoteToHistory, clearStoredHistory } from './storage.js';
import { renderQuote, renderHistory } from './render.js';

const quoteText = document.getElementById('quote-text');
const quoteAuthor = document.getElementById('quote-author');
const newBtn = document.getElementById('new-quote');
const copyBtn = document.getElementById('copy-btn');
const tweetBtn = document.getElementById('tweet-btn');
const clearHistoryBtn = document.getElementById('clear-history');
const favoriteBtn = document.getElementById('favorite-quote');
const categoryFilters = document.getElementById('category-filters');
const toggleAddFormBtn = document.getElementById('toggle-add-form');
const addQuoteForm = document.getElementById('add-quote-form');
const addQuoteStatus = document.getElementById('add-quote-status');

let quoteHistory = getHistory();
let currentQuote = null;
let selectedCategory = 'all';

function saveToHistory(quote) {
    quoteHistory = addQuoteToHistory(quote);
    renderHistory(quoteHistory);
}

async function newQuote() {
    newBtn.disabled = true;
    quoteText.textContent = 'Loading quote...';
    quoteAuthor.textContent = '';

    try {
        const q = await fetchQuote(3, 500, selectedCategory);
        currentQuote = q;
        renderQuote(q);
        saveToHistory(q);
    } catch (err) {
        console.error('Unexpected error fetching quote:', err);
        renderQuote({ content: 'Could not load quote.', author: '' });
    } finally {
        newBtn.disabled = false;
    }
}

copyBtn.addEventListener('click', async () => {
    const text = `"${quoteText.textContent}" ${quoteAuthor.textContent}`;

    try {
        await navigator.clipboard.writeText(text);
        copyBtn.textContent = 'Copied!';
        setTimeout(() => {
            copyBtn.textContent = 'Copy';
        }, 1500);
    } catch (err) {
        console.error('Copy failed', err);
        alert('Copy failed. Your browser may not support clipboard API.');
    }
});

tweetBtn.addEventListener('click', () => {
    const text = `"${quoteText.textContent}" ${quoteAuthor.textContent}`.trim();
    const tweetUrl = `https://twitter.com/intent/tweet?text=${encodeURIComponent(text)}`;

    window.open(
        tweetUrl,
        '_blank',
        'noopener,noreferrer,width=600,height=400'
    );
});

clearHistoryBtn.addEventListener('click', () => {
    quoteHistory = clearStoredHistory();
    renderHistory(quoteHistory);
});

newBtn.addEventListener('click', newQuote);

if (categoryFilters) {
    categoryFilters.addEventListener('click', (e) => {
        const pill = e.target.closest('button[data-category]');
        if (!pill) return;
        selectedCategory = pill.dataset.category;
        categoryFilters.querySelectorAll('.pill').forEach((btn) => {
            btn.classList.toggle('active', btn === pill);
        });
        newQuote();
    });
}

if (favoriteBtn) {
    favoriteBtn.addEventListener('click', async () => {
        if (!currentQuote?.id) return;
        favoriteBtn.disabled = true;
        try {
            const updated = await toggleFavoriteQuote(currentQuote.id);
            currentQuote = updated;
            renderQuote(updated);
        } catch (err) {
            console.warn('Favorite toggle failed:', err);
        } finally {
            favoriteBtn.disabled = false;
        }
    });
}

if (toggleAddFormBtn && addQuoteForm) {
    toggleAddFormBtn.addEventListener('click', () => {
        const isHidden = addQuoteForm.hidden;
        addQuoteForm.hidden = !isHidden;
        toggleAddFormBtn.setAttribute('aria-expanded', String(isHidden));
        toggleAddFormBtn.textContent = isHidden ? 'Close' : '+ Add Quote';
        if (addQuoteStatus) addQuoteStatus.textContent = '';
    });

    addQuoteForm.addEventListener('submit', async (e) => {
        e.preventDefault();
        const contentInput = document.getElementById('new-quote-content');
        const authorInput = document.getElementById('new-quote-author');
        const categoryInput = document.getElementById('new-quote-category');
        const submitBtn = document.getElementById('submit-quote');

        submitBtn.disabled = true;
        addQuoteStatus.textContent = 'Saving...';

        try {
            const created = await createQuote({
                content: contentInput.value,
                author: authorInput.value,
                categorySlug: categoryInput.value,
            });
            currentQuote = created;
            renderQuote(created);
            saveToHistory(created);
            contentInput.value = '';
            authorInput.value = '';
            addQuoteStatus.textContent = 'Saved to database!';
            setTimeout(() => {
                if (addQuoteStatus.textContent === 'Saved to database!') {
                    addQuoteStatus.textContent = '';
                }
            }, 5000);
        } catch (err) {
            addQuoteStatus.textContent = err.message || 'Could not save quote.';
        } finally {
            submitBtn.disabled = false;
        }
    });
}

if (typeof jest !== 'undefined') {
    module.exports = {
        renderQuote,
        saveToHistory,
        renderHistory: () => renderHistory(quoteHistory),
        fetchQuote,
        newQuote,
        FALLBACK
    };
} else {
    renderHistory(quoteHistory);
    newQuote();
}