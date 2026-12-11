import ErrorBoundary from "./app/ErrorBoundary"
import AppRoutes from "./app/routes"

const App = () => {
    return (
        <ErrorBoundary>
            <AppRoutes />
        </ErrorBoundary>
    )
}

export default App
