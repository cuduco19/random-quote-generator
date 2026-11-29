function getApiBase() {
    const isLocal = window.location.hostname === 'localhost' || window.location.hostname === '127.0.0.1';
    if (isLocal) return 'http://localhost:5000';

    const meta = document.querySelector('meta[name="api-base-url"]');
    const configured = meta?.getAttribute('content')?.trim();
    if (configured) return configured.replace(/\/$/, '');
    return 'http://localhost:5000';
}

export const FALLBACK = [
    { content: "Simplicity is the soul of efficiency.", author: "Austin Freeman", category: "Programming", categorySlug: "programming" },
    { content: "Code is like humor. When you have to explain it, it's bad.", author: "Cory House", category: "Programming", categorySlug: "programming" },
    { content: "First, solve the problem. Then, write the code.", author: "John Johnson", category: "Programming", categorySlug: "programming" }
];

const sleep = (ms) => new Promise((resolve) => setTimeout(resolve, ms));

export async function fetchQuote(maxRetries = 3, baseDelay = 500, category = 'all') {
    const baseUrl = getApiBase();
    const query = category && category !== 'all' ? `?category=${encodeURIComponent(category)}` : '';

    for (let attempt = 0; attempt < maxRetries; attempt++) {
        try {
            const res = await fetch(`${baseUrl}/api/quotes/random${query}`);

            if (!res.ok) {
                throw new Error(`API error: ${res.status}`);
            }

            const data = await res.json();
            const result = {
                content: data.content ?? data.quote,
                author: data.author || 'Unknown',
            };

            if (data.id !== undefined) result.id = data.id;
            if (data.category !== undefined) result.category = data.category;
            if (data.categorySlug !== undefined) result.categorySlug = data.categorySlug;
            if (data.isFavorite !== undefined) result.isFavorite = Boolean(data.isFavorite);

            return result;
        } catch (err) {
            if (attempt === maxRetries - 1) {
                console.warn(`All ${maxRetries} retries failed. Using fallback quote:`, err);
                break;
            }

            const expDelay = baseDelay * Math.pow(2, attempt);
            const half = expDelay / 2;
            const delay = Math.floor(half + Math.random() * half);

            console.warn(`Fetch attempt ${attempt + 1} failed. Retrying in ${delay}ms...`, err);
            await sleep(delay);
        }
    }

    const pool = category && category !== 'all'
        ? FALLBACK.filter((q) => q.categorySlug === category)
        : FALLBACK;
    const candidates = pool.length > 0 ? pool : FALLBACK;
    return candidates[Math.floor(Math.random() * candidates.length)];
}

export async function createQuote({ content, author, categorySlug }) {
    const res = await fetch(`${getApiBase()}/api/quotes`, {
        method: 'POST',
        headers: { 'Content-Type': 'application/json' },
        body: JSON.stringify({ content, author, categorySlug }),
    });
    if (!res.ok) {
        const errBody = await res.json().catch(() => ({}));
        throw new Error(errBody.message || `Failed to save quote (${res.status})`);
    }
    return res.json();
}

export async function toggleFavoriteQuote(id) {
    const res = await fetch(`${getApiBase()}/api/quotes/${encodeURIComponent(id)}/favorite`, {
        method: 'PATCH',
    });
    if (!res.ok) {
        throw new Error(`Failed to update favorite (${res.status})`);
    }
    return res.json();
}