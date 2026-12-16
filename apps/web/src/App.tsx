import { LeaderboardsPage } from './features/leaderboards/LeaderboardsPage'
import { SourceCredits } from './features/leaderboards/SourceCredits'
import { SiteHeader } from './features/leaderboards/SiteHeader'

export default function App() {
  return (
    <>
      <SiteHeader />
      <main className="sheet">
        <div className="page-head">
          <h1>Leader<em>boards</em></h1>
          <p className="lede">Ranking và leaderboard AI, gom theo nguồn.</p>
        </div>
        <LeaderboardsPage />
      </main>
      <SourceCredits />
    </>
  )
}
