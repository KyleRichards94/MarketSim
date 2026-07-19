import type {NewsFeedItem} from "@/types/Sessions/NewsFeed.ts";
import {gameDateStamp} from "@/lib/market/GameCalendar.ts";

export type NewsFeedVariant = "wire" | "modal";

interface NewsFeedPanelProps {
    news: NewsFeedItem[];
    simOpenTime: string;
    symbol?: string;
    title?: string;
    variant?: NewsFeedVariant;
    emptyMessage?: string;
}

// Session news wire — optionally filtered to one ticker (modal) or aggregated (dashboard).
export function NewsFeedPanel({
    news,
    simOpenTime,
    symbol,
    title = "Market Wire",
    variant = "wire",
    emptyMessage = "No stories yet — the wire fills as news breaks.",
}: NewsFeedPanelProps) {
    const articles = symbol ? news.filter(article => article.symbol === symbol) : news;
    const panelClass = `ml-news-panel${variant === "modal" ? " ml-news-panel--modal" : ""}`;

    return (
        <section className={panelClass} aria-label={title}>
            <h2 className="ml-news-panel-title">{title}</h2>
            {articles.length === 0
                ? <p className="ml-news-empty mb-0">{emptyMessage}</p>
                : (
                    <div className={`ml-news-scroll${variant === "modal" ? " ml-news-scroll--modal" : ""}`}>
                        {articles.map(article => (
                            <NewsArticle
                                key={article.id}
                                article={article}
                                simOpenTime={simOpenTime}
                                showTicker={!symbol}
                            />
                        ))}
                    </div>
                )}
        </section>
    );
}

function NewsArticle({article, simOpenTime, showTicker}: {
    article: NewsFeedItem;
    simOpenTime: string;
    showTicker: boolean;
}) {
    return (
        <article className="ml-news-article">
            <div className="ml-news-meta">
                <time className="ml-news-stamp" dateTime={article.brokeAtSimTime}>
                    {gameDateStamp(simOpenTime, article.brokeAtSimTime)}
                </time>
                {showTicker && <span className="ml-news-ticker">{article.symbol}</span>}
                <span className="ml-news-sector">{article.sector}</span>
            </div>
            <h3 className="ml-news-headline">{article.headline}</h3>
            <p className="ml-news-body">{article.details}</p>
            {article.forecasts && (
                <p className="ml-news-aside">
                    <span className="ml-news-aside-label">Outlook</span>
                    {article.forecasts}
                </p>
            )}
            {article.expertOpinions && (
                <blockquote className="ml-news-quote">{article.expertOpinions}</blockquote>
            )}
        </article>
    );
}
