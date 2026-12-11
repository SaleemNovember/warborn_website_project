import { Component } from "react"

class ErrorBoundary extends Component {
    state = { error: null }

    static getDerivedStateFromError(error) {
        return { error }
    }

    componentDidCatch(error, info) {
        console.error("Unhandled UI error", error, info)
    }

    handleReset = () => {
        this.setState({ error: null })
        window.location.assign("/")
    }

    render() {
        if (this.state.error) {
            return (
                <div className="error-boundary" role="alert">
                    <h1>Something went wrong</h1>
                    <p>The page could not be displayed.</p>
                    <button type="button" onClick={this.handleReset}>Back to home</button>
                </div>
            )
        }

        return this.props.children
    }
}

export default ErrorBoundary
