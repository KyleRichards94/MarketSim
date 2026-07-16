import type {NewsFeedItem} from "@/types/Sessions/NewsFeed.ts";
import {gameDateStamp} from "@/lib/market/GameCalendar.ts";

// The Market Wire: every story the session has broken, newest first, aggregated under the grid.
// Articles are plain editorial text on purpose — no direction arrows, no magnitude, no
// countdown. If a player wants to know whether the news is good for a ticker, they read it.
export function NewsFeedPanel({news, simOpenTime}: { news: NewsFeedItem[]; simOpenTime: string }) {
    return (
        <section className="ml-news-panel">
            <h6 className="ml-section-title">Market Wire</h6>
            {news.length === 0
                ? <p className="ml-hint mb-0">No stories yet — the wire fills as news breaks.</p>
                : (
                    <div className="ml-news-scroll">
                        {news.map(article => <NewsArticle key={article.id} article={article} simOpenTime={simOpenTime}/>)}
                    </div>
                )}
        </section>
    );
}

function NewsArticle({article, simOpenTime}: { article: NewsFeedItem; simOpenTime: string }) {
    return (
        <article className="ml-news-article">
            <div className="ml-news-meta">
                <span className="ml-news-stamp">{gameDateStamp(simOpenTime, article.brokeAtSimTime)}</span>
                <span className="ml-news-ticker">{article.symbol}</span>
                <span className="ml-news-sector">{article.sector}</span>
            </div>
            <div className="ml-news-headline">{article.headline}</div>
            <p className="ml-news-body">{article.details}</p>
            {article.forecasts && <p className="ml-news-aside">{article.forecasts}</p>}
            {article.expertOpinions && <p className="ml-news-aside">“{article.expertOpinions}”</p>}
        </article>
    );
}
