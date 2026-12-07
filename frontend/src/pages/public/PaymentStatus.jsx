import { useSearchParams } from 'react-router-dom';

const PaymentStatus = () => {
  const [searchParams] = useSearchParams();
  const status = searchParams.get('razorpay_payment_link_status');
  const paymentId = searchParams.get('razorpay_payment_id');
  const isMock = searchParams.get('mock') === '1';

  return (
    <div className="min-h-screen bg-slate-50 flex items-center justify-center p-4">
      <div className="max-w-md w-full bg-white border border-slate-200 rounded-2xl p-6 shadow-xs text-center space-y-3">
        <div className="w-12 h-12 mx-auto rounded-full bg-emerald-100 text-emerald-700 flex items-center justify-center text-xl font-bold">
          ✓
        </div>
        <h1 className="text-lg font-bold text-slate-900">
          {isMock ? 'Simulated Payment Link Page' : 'Payment Submitted'}
        </h1>
        <p className="text-xs text-slate-600 leading-relaxed">
          {status === 'paid'
            ? 'Thank you! Your payment was submitted to Razorpay. Your membership will activate automatically as soon as webhook verification completes, and your receipt will arrive by email and SMS.'
            : 'Once your payment completes on Razorpay, your gym membership activates automatically and your receipt is delivered via email and SMS.'}
        </p>
        {paymentId && (
          <div className="text-[11px] text-slate-500 bg-slate-50 border border-slate-200 rounded-lg py-2 px-3 font-mono">
            Razorpay Ref: {paymentId}
          </div>
        )}
      </div>
    </div>
  );
};

export default PaymentStatus;
