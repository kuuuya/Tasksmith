import { BrowserRouter, Route, Routes } from 'react-router'
import { TasksPage } from '../pages/tasks-page'
import { AppProviders } from './providers'

export function App() {
  return (
    <AppProviders>
      <BrowserRouter>
        <Routes>
          <Route path="/" element={<TasksPage />} />
        </Routes>
      </BrowserRouter>
    </AppProviders>
  )
}
